import Foundation
import Testing
import PlatformSupport
@testable import ClaudeProfilesCore

/// Claude Desktop for Windows keeps its data in %LOCALAPPDATA%\Claude-Data\<package>
/// since late 2026, out of reach of the `Claude` link profiles switch.
final class ExternalDataDirTests {
    let fm = FileManager.default
    let home: URL
    let pm: ProfileManager
    let org = "b9589ac7-88be-4169-803d-df4e9199cb77"
    let otherOrg = "1d97db2f-3b3c-4d9c-bbd4-85bc56a22df8"

    init() throws {
        home = fm.temporaryDirectory.appendingPathComponent("external-data-tests-\(UUID().uuidString)")
        try fm.createDirectory(at: home, withIntermediateDirectories: true)
        pm = ProfileManager(home: home)
    }

    deinit {
        try? fm.removeItem(at: home)
    }

    var local: URL { home.appendingPathComponent("AppData/Local") }

    func write(_ text: String, to url: URL) throws {
        try fm.createDirectory(at: url.deletingLastPathComponent(), withIntermediateDirectories: true)
        try text.write(to: url, atomically: true, encoding: .utf8)
    }

    /// config.json the way Claude writes it after a login: a dxt key per org.
    func config(org: String) -> String {
        #"{"dxt:allowlistLastUpdated:\#(org)":"2026-12-20T18:00:00.000Z"}"#
    }

    /// A simple-cache usage entry, as UsageReaderTests builds them.
    func usageEntry(org: String, percent: Double) -> Data {
        let key = "1/0/https://claude.ai/api/organizations/\(org)/usage?via=plan&pace=1"
        var data = Data(UsageReader.entryMagic)
        for value in [UInt32(5), UInt32(key.utf8.count), UInt32(0)] {
            withUnsafeBytes(of: value.littleEndian) { data.append(contentsOf: $0) }
        }
        data.append(contentsOf: [0, 0, 0, 0])
        data.append(key.data(using: .utf8)!)
        data.append(#"{"five_hour":null,"seven_day":{"utilization":\#(percent),"resets_at":null}}"#.data(using: .utf8)!)
        return data
    }

    func writeUsage(in dir: URL, org: String, percent: Double) throws {
        let cache = dir.appendingPathComponent("Cache/Cache_Data")
        try fm.createDirectory(at: cache, withIntermediateDirectories: true)
        try usageEntry(org: org, percent: percent).write(to: cache.appendingPathComponent("0123456789abcdef_0"))
    }

    @Test func testFindsClaudeDataAndOldPackageFolders() throws {
        let current = local.appendingPathComponent("Claude-Data/claude_pzs8sxrjxfjjc")
        try write(config(org: org), to: current.appendingPathComponent("config.json"))
        try write("Do not delete", to: local.appendingPathComponent("Claude-Data/README.txt"))
        let packaged = local.appendingPathComponent("Packages/Claude_pzs8sxrjxfjjc/LocalCache/Roaming/Claude")
        try fm.createDirectory(at: packaged.appendingPathComponent("Cache"), withIntermediateDirectories: true)
        // Claude leaves only a marker behind once it has moved the data out.
        let moved = local.appendingPathComponent("Packages/Claude_other/LocalCache/Roaming/Claude")
        try write("{}", to: moved.appendingPathComponent(".user-data-left.claude_other"))

        let found = pm.externalDataDirs(localAppData: local).map(\.standardizedFileURL.path)
        #expect(found == [current.standardizedFileURL.path, packaged.standardizedFileURL.path])
    }

    @Test func testNothingFoundWithoutClaudeData() {
        #expect(pm.externalDataDirs(localAppData: local).isEmpty)
    }

    #if os(Windows)
    @Test func testActiveProfileReadsClaudeDataUsage() throws {
        try pm.migrate(name: "main") // an empty profile, as on an MSIX install
        let data = local.appendingPathComponent("Claude-Data/claude_pzs8sxrjxfjjc")
        try write(config(org: org), to: data.appendingPathComponent("config.json"))
        try writeUsage(in: data, org: org, percent: 2)

        let usage = try #require(pm.usage(profile: "main"))
        #expect(usage.sevenDay?.percent == 2)
        #expect(usage.orgID == org)
    }

    @Test func testAnotherAccountsClaudeDataIsNotTaken() throws {
        try pm.migrate(name: "main")
        try write(config(org: otherOrg), to: pm.profilesDir.appendingPathComponent("main/config.json"))
        try pm.createProfile(name: "work")
        let data = local.appendingPathComponent("Claude-Data/claude_pzs8sxrjxfjjc")
        try write(config(org: org), to: data.appendingPathComponent("config.json"))
        try writeUsage(in: data, org: org, percent: 2)

        // main signed in to another org: Claude-Data is someone else's.
        #expect(pm.usage(profile: "main") == nil)
        // Only the active profile reads it.
        try pm.switchTo(name: "work")
        #expect(pm.usage(profile: "work")?.sevenDay?.percent == 2)
        #expect(pm.usage(profile: "main") == nil)
    }
    #endif
}
