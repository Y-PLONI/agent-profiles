import Foundation
import Testing
@testable import ClaudeProfilesCore

/// Following Claude Desktop: one ~/.claude, one login per account.
final class CLIFollowDesktopTests {
    let fm = FileManager.default
    var home: URL!
    var cli: CLIProfileManager!
    var desktop: ProfileManager!

    let first = "11111111-aaaa-4bbb-8ccc-000000000001"
    let second = "22222222-aaaa-4bbb-8ccc-000000000002"

    init() throws {
        home = fm.temporaryDirectory.appendingPathComponent("claude-follow-tests-\(UUID().uuidString)")
        try fm.createDirectory(at: home, withIntermediateDirectories: true)
        cli = CLIProfileManager(home: home)
        desktop = ProfileManager(home: home)
    }

    deinit {
        try? fm.removeItem(at: home)
    }

    private var configFile: URL { home.appendingPathComponent(".claude.json") }

    private func writeConfig(account: String?) throws {
        var config: [String: Any] = ["mcpServers": ["docs": ["command": "docs"]], "numStartups": 7]
        if let account { config["oauthAccount"] = ["accountUuid": account, "emailAddress": "\(account.prefix(1))@example.com"] }
        try JSONSerialization.data(withJSONObject: config).write(to: configFile)
        try fm.setAttributes([.posixPermissions: 0o600], ofItemAtPath: configFile.path)
    }

    private func config() throws -> [String: Any] {
        try #require(try JSONSerialization.jsonObject(with: Data(contentsOf: configFile)) as? [String: Any])
    }

    private func shownAccount() throws -> String? {
        (try config()["oauthAccount"] as? [String: Any])?["accountUuid"] as? String
    }

    private func makeDesktopProfiles() throws {
        try desktop.migrate(name: "one")
        try desktop.createProfile(name: "two")
        for (name, account) in [("one", first), ("two", second)] {
            let json: [String: Any] = ["oauth:tokenCacheV2": "sealed", "lastKnownAccountUuid": account]
            try JSONSerialization.data(withJSONObject: json)
                .write(to: desktop.profilesDir.appendingPathComponent(name).appendingPathComponent("config.json"))
        }
    }

    @Test func desktopSwitchMovesTheLoginAndKeepsEverythingElse() throws {
        try makeDesktopProfiles()
        try writeConfig(account: first)
        try desktop.startCLIFollowing()
        #expect(cli.followsDesktop && cli.activeProfile() == nil)
        // The account the CLI is signed in to already needs no new login.
        #expect(try followSlot() == "")

        try desktop.switchTo(name: "two")
        #expect(try followSlot() == second)
        #expect(try shownAccount() == nil) // unknown so far: Claude Code asks
        #expect(try config()["numStartups"] as? Int == 7)
        #expect(try config()["mcpServers"] != nil)
        #expect(try fm.attributesOfItem(atPath: configFile.path)[.posixPermissions] as? Int == 0o600)

        // Claude Code signs the second account in and remembers it.
        try writeConfig(account: second)
        try desktop.switchTo(name: "one")
        #expect(try followSlot() == "")
        #expect(try shownAccount() == first)

        try desktop.switchTo(name: "two")
        #expect(try shownAccount() == second)

        // Stopping goes back to the login Claude Code had, details and all.
        try cli.stopFollowingDesktop()
        #expect(!cli.followsDesktop)
        #expect(try shownAccount() == first)
    }

    @Test func pickingAProfileStopsFollowing() throws {
        try makeDesktopProfiles()
        try writeConfig(account: first)
        try desktop.startCLIFollowing()
        try cli.createProfile(name: "work")
        try cli.setActive("work")
        #expect(!cli.followsDesktop && cli.activeProfile() == "work")
    }

    @Test func notFollowingLeavesTheConfigAlone() throws {
        try makeDesktopProfiles()
        try writeConfig(account: first)
        let before = try Data(contentsOf: configFile)
        try desktop.switchTo(name: "two")
        try desktop.followInCLI()
        #expect(try Data(contentsOf: configFile) == before)
        #expect(!cli.followsDesktop)
    }

    @Test func accountIDsThatAreNotIDsAreIgnored() throws {
        try writeConfig(account: first)
        try cli.startFollowingDesktop(accountID: "../../escape")
        #expect(try followSlot() == "")
        #expect(!fm.fileExists(atPath: cli.loginsDir.path))
    }

    /// The real script, with a `claude` that reports what it was given.
    @Test func shimPointsOnlyTheLoginAtTheAccount() throws {
        try makeDesktopProfiles()
        try writeConfig(account: first)
        try cli.installShim()
        try desktop.startCLIFollowing()
        let bin = home.appendingPathComponent("bin")
        try fm.createDirectory(at: bin, withIntermediateDirectories: true)
        let fake = bin.appendingPathComponent("claude")
        try #"#!/bin/sh\#necho "${CLAUDE_CONFIG_DIR:-none}|${CLAUDE_SECURESTORAGE_CONFIG_DIR:-none}""#
            .write(to: fake, atomically: true, encoding: .utf8)
        try fm.setAttributes([.posixPermissions: 0o755], ofItemAtPath: fake.path)

        func run(_ extra: [String: String] = [:]) throws -> String {
            let process = Process()
            process.executableURL = cli.shim
            process.environment = ["HOME": home.path,
                                   "PATH": "\(cli.shim.deletingLastPathComponent().path):\(bin.path):/usr/bin:/bin"]
                .merging(extra) { _, new in new }
            let out = Pipe()
            process.standardOutput = out
            try process.run()
            process.waitUntilExit()
            return String(decoding: out.fileHandleForReading.readDataToEndOfFile(), as: UTF8.self)
                .trimmingCharacters(in: .whitespacesAndNewlines)
        }

        #expect(try run() == "none|none")
        try desktop.switchTo(name: "two")
        let login = cli.loginsDir.appendingPathComponent(second).path
        #expect(try run() == "none|\(login)")
        // An explicit choice wins.
        #expect(try run(["CLAUDE_CONFIG_DIR": "/elsewhere"]) == "/elsewhere|none")
        #expect(try run(["CLAUDE_SECURESTORAGE_CONFIG_DIR": "/own"]) == "none|/own")
    }

    private func followSlot() throws -> String {
        try String(contentsOf: cli.cliDir.appendingPathComponent("follow"), encoding: .utf8)
            .trimmingCharacters(in: .whitespacesAndNewlines)
    }
}
