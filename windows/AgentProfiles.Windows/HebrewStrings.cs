using System.Collections.Generic;

namespace AgentProfiles.Windows;

/// <summary>
/// The Hebrew catalog, keyed by the English source sentence (see <see cref="L10n.Tr"/>).
/// A sentence is translated whole; placeholders such as {0} and {1} may change
/// places. Terms match the Mac app's catalog, so both apps read alike.
/// scripts/tests/test_windows_localization.py checks that every sentence in the
/// code has an entry here and that the placeholders agree.
/// </summary>
public static class HebrewStrings
{
    // Entries use the indexer, not collection-initializer Add, so a repeated key
    // can never throw while the type loads (the script test reports it instead).
    public static readonly Dictionary<string, string> Catalog = new()
    {
        // The engine and the app itself
        ["Agent Profiles is still busy with the last change."] = "Agent Profiles עדיין עסוק בשינוי האחרון.",
        ["The engine answered with nothing."] = "המנוע לא החזיר תשובה.",
        ["agent-profiles.exe is missing from {0}."] = "הקובץ agent-profiles.exe חסר בתיקייה {0}.",
        ["The engine could not start."] = "לא ניתן להפעיל את המנוע.",
        ["The engine took too long to answer."] = "המנוע התעכב יותר מדי עם התשובה.",
        ["The engine failed ({0})."] = "המנוע נכשל ({0}).",

        // Numbers, times and durations
        ["{0}% used"] = "{0}% נוצלו",
        ["{0}% left"] = "נותרו {0}%",
        ["Resets now"] = "מתחדש כעת",
        ["Resets in {0}"] = "מתחדש בעוד {0}",
        ["{0}d {1}h"] = "{0} י׳ {1} ש׳",
        ["{0}h {1}m"] = "{0} ש׳ {1} דק׳",
        ["{0}m"] = "{0} דק׳",
        ["Updated just now"] = "עודכן כעת",
        ["Updated {0} ago"] = "עודכן לפני {0}",
        ["{0:0.0}M tokens"] = "{0:0.0}M טוקנים",
        ["{0:0.0}K tokens"] = "{0:0.0}K טוקנים",
        ["{0} tokens"] = "{0} טוקנים",

        // Tray icon and its menu
        ["System"] = "לפי שפת המערכת",
        ["Agent Profiles — {0}"] = "Agent Profiles — {0}",
        ["Session: {0}"] = "מכסה נוכחית: {0}",
        ["Weekly: {0}"] = "מכסה שבועית: {0}",
        ["Open"] = "פתיחה",
        ["Refresh"] = "רענון",
        ["Refreshing…"] = "מרענן…",
        ["Settings…"] = "הגדרות…",
        ["Quit Agent Profiles"] = "יציאה מ־Agent Profiles",

        // Panel
        ["Cost"] = "עלות",
        ["Today"] = "היום",
        ["Yesterday"] = "אתמול",
        ["30 Days"] = "30 יום",
        ["Adding up local logs…"] = "מסכם את היומנים המקומיים…",
        ["est."] = "משוער",
        ["No Claude Desktop profiles yet. Set them up in Settings."] = "עדיין אין פרופילים של Claude Desktop. אפשר להגדיר אותם בהגדרות.",
        ["No usage seen yet. Claude Desktop shows it once it has checked its limits."] = "עדיין לא נראו נתוני שימוש. Claude Desktop מציג אותם לאחר שהוא בודק את המכסות שלו.",
        ["Session"] = "מכסה נוכחית",
        ["Weekly"] = "מכסה שבועית",
        ["Model"] = "מודל",
        ["{0:0.00} {1} of {2:0.00}"] = "{0:0.00} {1} מתוך {2:0.00}",
        ["Extra usage"] = "שימוש נוסף",
        ["Default"] = "ברירת מחדל",
        ["Switching Claude Code"] = "מחליף פרופיל ב־Claude Code",
        ["Loading usage…"] = "טוען נתוני שימוש…",
        ["No usage limits reported."] = "לא דווחו מכסות שימוש.",
        ["Switching {0} to {1}"] = "{0}: עובר אל {1}",
        ["Settings"] = "הגדרות",
        ["{0}: switch failed"] = "{0}: המעבר נכשל",

        // Panel: cost card
        ["API list prices for what the local logs show; on a subscription, not a bill."] = "לפי מחירון ה־API, עבור מה שמופיע ביומנים המקומיים. במנוי זה לא חשבון לתשלום.",
        ["Hide daily history"] = "הסתרת ההיסטוריה היומית",
        ["Show daily history and top models"] = "הצגת ההיסטוריה היומית והמודלים המובילים",
        ["Last 30 days"] = "30 הימים האחרונים",
        ["Top models · {0}"] = "המודלים המובילים · {0}",
        ["Top models"] = "המודלים המובילים",
        ["{0:0.0}B tokens"] = "{0:0.0}B טוקנים",

        // Panel: tabs, cards and pace
        ["All"] = "הכול",
        ["Overview"] = "סקירה",
        ["Closest to running out first"] = "הקרובים לסיום המכסה מופיעים ראשונים",
        ["Open {0} usage dashboard"] = "פתיחת לוח השימוש של {0}",
        ["Status"] = "סטטוס",
        ["Reported problem at {0}, from its status page:"] = "תקלה מדווחת ב־{0}, לפי דף הסטטוס שלה:",
        ["Weekly · {0}"] = "מכסה שבועית · {0}",
        ["Resets {0}"] = "מתחדש: {0}",
        ["tomorrow {0}"] = "מחר {0}",
        ["~{0}% left at reset"] = "יישארו כ־{0}% באיפוס",
        ["~{0}% spare"] = "מרווח של כ־{0}%",
        ["Limit in {0}"] = "המכסה תיגמר בעוד {0}",
        ["Limit reached"] = "המכסה נוצלה",
        ["Show as countdown"] = "הצגה כספירה לאחור",
        ["Show as clock time"] = "הצגה כשעה",
        ["Show what's left"] = "הצגת היתרה",
        ["Show what's used"] = "הצגת הניצול",
        ["5h"] = "5 ש׳",
        ["Wk"] = "שב׳",
        ["Mo"] = "חודש",
        ["Day"] = "יום",

        // Panel: accounts, actions and footer
        ["Switch Account"] = "מעבר לחשבון אחר",
        ["Week"] = "שבוע",
        ["Most left"] = "הכי הרבה נותר",
        ["Session (5h)"] = "מכסה נוכחית (5 ש׳)",
        ["{0}: no data yet"] = "{0}: אין עדיין נתונים",
        ["New Profile"] = "פרופיל חדש",
        ["Set Up"] = "הגדרה",
        ["Add Account"] = "הוספת חשבון",
        ["Dashboard"] = "לוח שימוש",
        ["Copy Image"] = "העתקת תמונה",
        ["Manage"] = "ניהול",
        ["Show email addresses"] = "הצגת כתובות המייל",
        ["Hide email addresses"] = "הסתרת כתובות המייל",

        // Settings
        ["Agent Profiles Settings"] = "הגדרות Agent Profiles",
        ["Tray icon"] = "סמל במגש המערכת",
        ["Show usage for"] = "הצגת השימוש של",
        ["Follow the active app"] = "מעקב אחר האפליקציה הפעילה",
        ["Show used instead of left"] = "הצגת הניצול במקום היתרה",
        ["Bringing Claude, ChatGPT/Codex or Antigravity to the front switches the icon to it."] = "העברת Claude, ChatGPT/Codex או Antigravity לקדמת המסך מחליפה את הסמל אליה.",
        ["The panel, the icon's bars and its tooltip show how much is used."] = "החלונית, הפסים בסמל והטקסט שמופיע במעבר עכבר יראו כמה נוצל.",
        ["Show provider status incidents"] = "הצגת תקלות מדפי הסטטוס",
        ["From each provider's public status page. Hide one with its ✕ until it is resolved."] = "מדף הסטטוס הציבורי של כל ספק. אפשר להסתיר תקלה בלחיצה על ה־✕ שלה, עד שהיא נפתרת.",
        ["Hide until it is resolved"] = "הסתרה עד שהתקלה תיפתר",
        ["Top bar"] = "פס עליון",
        ["Bottom bar"] = "פס תחתון",
        ["More Providers"] = "ספקים נוספים",
        ["Looking for providers…"] = "מחפש ספקים…",
        ["Not signed in"] = "לא מחובר",
        ["In use"] = "בשימוש",
        ["Claude Code uses"] = "Claude Code משתמש בפרופיל",
        ["Profile shim"] = "מעטפת הפרופילים",
        ["Codex accounts"] = "חשבונות Codex",
        ["Each reads the sign-in its own app or CLI keeps on this PC, and sends it only to its own service."] = "כל ספק קורא את פרטי ההתחברות שהאפליקציה או שורת הפקודה שלו שומרות במחשב זה, ושולח אותם רק לשירות שלו.",
        ["Save the Claude account signed in now as your first profile. Claude closes and opens again."] = "חשבון Claude המחובר כעת יישמר כפרופיל הראשון. Claude ייסגר ויפתח מחדש.",
        ["Name"] = "שם",
        ["Set up profiles"] = "הגדרת פרופילים",
        ["Setting up Claude Desktop profiles"] = "מגדיר פרופילים של Claude Desktop",
        ["New profile"] = "פרופיל חדש",
        ["Create"] = "יצירה",
        ["Creating a profile"] = "יוצר פרופיל",
        ["Each Claude Code profile is its own config folder. A small claude.cmd placed first on your PATH picks the one chosen in the panel."] = "כל פרופיל של Claude Code הוא תיקיית הגדרות נפרדת. קובץ claude.cmd קטן, שממוקם ראשון ב־PATH, בוחר את הפרופיל שנבחר בחלונית.",
        ["Install the claude profile shim"] = "התקנת מעטפת הפרופילים של claude",
        ["New Claude Code profile"] = "פרופיל חדש ל־Claude Code",
        ["Add an account: a console opens to sign in with codex login. The account in use stays saved and comes back if you cancel."] = "הוספת חשבון: ייפתח חלון מסוף להתחברות באמצעות codex login. החשבון שבשימוש נשמר, ויוחזר אם תבטלו.",
        ["Add Codex account…"] = "הוספת חשבון Codex…",
        ["Language"] = "שפה",
        ["Language changes take effect after restarting Agent Profiles."] = "שינוי השפה ייכנס לתוקף לאחר הפעלה מחדש של Agent Profiles.",
        ["Startup"] = "הפעלה",
        ["Launch at sign-in"] = "הפעלה עם הכניסה למערכת",
        ["Engine: {0}"] = "מנוע: {0}",
        ["The claude profile shim is installed and first on your PATH."] = "מעטפת הפרופילים של claude מותקנת וראשונה ב־PATH.",
        ["Installed {0}."] = "הותקן: {0}",
        ["Put its folder first on your PATH now? Terminals opened afterwards use it."] = "להציב את התיקייה שלו בראש ה־PATH עכשיו? חלונות מסוף שייפתחו לאחר מכן ישתמשו בו.",
        ["Claude Code setup failed"] = "ההגדרה של Claude Code נכשלה",
        ["Codex sign-in could not start"] = "לא ניתן להתחיל את ההתחברות ל־Codex",
        ["{0} failed"] = "{0}: הפעולה נכשלה",
        ["Shared session history"] = "היסטוריית סשנים משותפת",
        ["Turning shared history on"] = "מפעיל היסטוריית סשנים משותפת",
        ["Turning shared history off"] = "מכבה היסטוריית סשנים משותפת",
        ["One list of Claude Code and Cowork sessions in Claude Desktop for every profile. Claude closes and opens again; the sessions are backed up first."] = "רשימה אחת של סשנים מ־Claude Code ומ־Cowork ב־Claude Desktop, משותפת לכל הפרופילים. Claude ייסגר וייפתח מחדש, ולפני כן יישמר גיבוי של הסשנים.",
        ["The shared session list isn't joined to this account yet. Claude closes and opens again."] = "רשימת הסשנים המשותפת עדיין לא מחוברת לחשבון הזה. Claude ייסגר וייפתח מחדש.",
        ["Join the shared list"] = "חיבור לרשימה המשותפת",
        ["Joining the shared session list"] = "מחבר לרשימת הסשנים המשותפת",

        // Titles the engine reports in English, translated when they are shown
        ["Credits"] = "נקודות זכות",
        ["Credits used"] = "נקודות זכות שנוצלו",
        ["Overage"] = "חריגה",
        ["Overage charges"] = "חיובי חריגה",
        ["Balance"] = "יתרה",
        ["On-demand"] = "לפי שימוש",
        ["Team on-demand"] = "לפי שימוש בצוות",
        ["Included"] = "כלול",
        ["Requests"] = "בקשות",
    };
}
