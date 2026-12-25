namespace MaxaPCOff.App;

public static class Loc
{
    public static string Language = "en";
    public static string T(string key) => Texts.TryGetValue(key, out var t) ? (Language == "bg" ? t.Bg : t.En) : key;
    public static string F(string key, params object[] a) => string.Format(T(key), a);

    private static readonly Dictionary<string, (string En, string Bg)> Texts = new()
    {
        ["home"] = ("Home", "Начало"), ["schedule"] = ("Schedule", "График"), ["exceptions"] = ("Exceptions", "Изключения"),
        ["history"] = ("History", "История"), ["settings"] = ("Settings", "Настройки"),
        ["until.ShutDown"] = ("turns off {0} at {1}", "изключване {0} в {1}"), ["until.Restart"] = ("restarts {0} at {1}", "рестарт {0} в {1}"),
        ["until.Sleep"] = ("sleeps {0} at {1}", "заспиване {0} в {1}"), ["until.Lock"] = ("locks {0} at {1}", "заключване {0} в {1}"),
        ["today"] = ("today", "днес"), ["tomorrow"] = ("tomorrow", "утре"),
        ["waiting"] = ("WAITING", "ЧАКАМ"), ["off"] = ("OFF", "СПРЯНО"), ["noplan"] = ("no day is chosen", "няма избран ден"), ["offhint"] = ("the schedule is off", "графикът е спрян"),
        ["finishing"] = ("the work is done", "работата приключи"),
        ["waitlimit"] = ("at the latest until {0}", "най-късно до {0}"), ["nolimit"] = ("with no time limit", "без граница"),
        ["days"] = ("{0} d {1} h", "{0} д {1} ч"),
        ["snooze"] = ("Postpone {0} min", "Отложи {0} мин"), ["skip"] = ("Not tonight", "Тази нощ не"), ["undoskip"] = ("Restore tonight", "Върни за тази нощ"),
        ["cancel"] = ("Cancel", "Отказ"), ["now"] = ("Turn off now", "Изключи сега"), ["now.Restart"] = ("Restart now", "Рестартирай сега"), ["now.Sleep"] = ("Sleep now", "Заспи сега"), ["now.Lock"] = ("Lock now", "Заключи сега"),
        ["skippednote"] = ("The time on {0} is skipped. After that the schedule works again by itself.", "Пропуска се {0}. След това графикът важи пак сам."),
        ["snoozednote"] = ("Postponed for this time only.", "Отложено само за този път."),
        ["busynow"] = ("Working now: {0}", "В момента работи: {0}"), ["busynone"] = ("Nothing from “Exceptions” is working now.", "В момента не работи нищо от „Изключения“."),
        ["trialbar"] = ("Trial mode: the computer will not really be turned off.", "Режим проба: компютърът няма да бъде изключен наистина."),
        ["asknow"] = ("Turn off now?", "Да действам ли сега?"), ["asknow2"] = ("Save your open files first.", "Първо запази отворените си файлове."),
        ["immediately"] = ("Right away", "Веднага"), ["whendone"] = ("When the work is done", "Щом приключи работата"),
        ["sched.t"] = ("When to act", "Кога да действа"), ["sched.h"] = ("Each day can have its own time. A time after midnight belongs to the new day: the night from Friday to Saturday is under Saturday.", "Всеки ден може да има свой час. Часът след полунощ е към новия ден: нощта от петък срещу събота е при събота."),
        ["sched.on"] = ("The schedule works", "Графикът работи"), ["sched.all"] = ("Monday’s time for all days", "Часът от понеделник за всички дни"), ["badtime"] = ("Write the time like 01:23", "Напиши часа така: 01:23"),
        ["exc.t"] = ("What to wait for", "Какво да се изчаква"), ["exc.h"] = ("If something chosen here is working at the set time, the computer stays on until it finishes.", "Ако нещо избрано тук работи в определения час, компютърът остава включен, докато то приключи."),
        ["w.claude"] = ("Claude Code", "Claude Code"), ["w.network"] = ("Download or upload", "Сваляне или качване"), ["w.backup"] = ("MaxaBackup", "Архивиране с MaxaBackup"), ["w.copy"] = ("Copying files", "Копиране на файлове"),
        ["w.fullscreen"] = ("Full-screen film, game or presentation", "Филм, игра или презентация на цял екран"), ["w.updates"] = ("Windows updates and installing", "Обновяване на Windows и инсталиране"), ["w.remote"] = ("Remote connection to this computer", "Отдалечена връзка към този компютър"), ["w.vm"] = ("Virtual machine", "Виртуална машина"),
        ["d.claude"] = ("while an answer or a task is not finished", "докато отговор или задача не е завършена"), ["d.network"] = ("above {0} Mbit/s", "над {0} Mbit/s"), ["d.backup"] = ("while it is reading or writing", "докато чете или записва"), ["d.copy"] = ("with Explorer, robocopy or TeraCopy", "с Explorer, robocopy или TeraCopy"),
        ["d.fullscreen"] = ("while it fills the screen", "докато заема целия екран"), ["d.updates"] = ("while they are being installed", "докато се инсталират"), ["d.remote"] = ("Remote Desktop or MaxaRemote", "Remote Desktop или MaxaRemote"), ["d.vm"] = ("VirtualBox or VMware, while it is running", "VirtualBox или VMware, докато е пусната"),
        ["prog.t"] = ("Your programs", "Твои програми"), ["prog.h"] = ("Choose a program that is running now, or type its name.", "Избери програма, която работи сега, или напиши името ѝ."), ["add"] = ("Add", "Добави"), ["remove"] = ("Remove", "Махни"), ["pick"] = ("Choose…", "Избери…"),
        ["Open"] = ("while open", "докато е отворена"), ["Working"] = ("while working", "докато работи"),
        ["limit.t"] = ("How long to wait at most", "Най-дълго изчакване"), ["limit.h"] = ("A forgotten program could otherwise keep the computer on all night.", "Иначе забравена програма може да държи компютъра включен цяла нощ."), ["hours"] = ("{0} h", "{0} ч"), ["minutes"] = ("{0} min", "{0} мин"), ["unlimited"] = ("no limit", "без граница"), ["other"] = ("other, minutes:", "друго, минути:"),
        ["after.t"] = ("And then", "А след това"), ["ActAnyway"] = ("act anyway", "действай въпреки това"), ["SkipTonight"] = ("give up for tonight", "откажи се за тази нощ"),
        ["his.t"] = ("What happened", "Какво е станало"), ["his.none"] = ("Nothing yet.", "Още няма нищо."),
        ["set.action"] = ("What to do", "Какво да прави"), ["ShutDown"] = ("Shut down", "Изключване"), ["Restart"] = ("Restart", "Рестарт"), ["Sleep"] = ("Sleep", "Заспиване"), ["Lock"] = ("Lock", "Заключване"),
        ["set.warn"] = ("Warn before, minutes", "Предупреждение, минути преди това"), ["set.snooze"] = ("“Postpone” adds, minutes", "„Отложи“ добавя, минути"),
        ["set.auto"] = ("Start with Windows, hidden by the clock", "Пускай с Windows, скрита до часовника"), ["set.trial"] = ("Trial mode: everything works, but nothing is turned off", "Режим проба: всичко работи, но нищо не се изключва"),
        ["set.force"] = ("Close programs by force (unsaved files are lost)", "Затваряй програмите насила (незаписаното се губи)"), ["set.lang"] = ("Language", "Език"),
        ["warn.t"] = ("The computer turns off in {0}", "Компютърът се изключва след {0}"), ["warn.Restart"] = ("The computer restarts in {0}", "Компютърът се рестартира след {0}"), ["warn.Sleep"] = ("The computer goes to sleep in {0}", "Компютърът заспива след {0}"), ["warn.Lock"] = ("The computer locks in {0}", "Компютърът се заключва след {0}"),
        ["warn.busy"] = ("I will wait for: {0}", "Ще изчакам: {0}"), ["warn.save"] = ("Save your open files.", "Запази отворените си файлове."), ["hide"] = ("Hide", "Скрий"),
        ["open"] = ("Open", "Отвори"), ["exit"] = ("Exit", "Изход"), ["waitingfor"] = ("Waiting for: {0}", "Чакам: {0}"),
        ["h.warned"] = ("Warning for {0}", "Предупреждение за {0}"), ["h.waiting"] = ("Waited for: {0}", "Изчаква: {0}"), ["h.limit"] = ("The waiting limit was reached. Still working: {0}", "Границата на чакането е достигната. Още работи: {0}"), ["h.gaveup"] = ("Gave up for tonight", "Отказ за тази нощ"),
        ["h.snoozed"] = ("Postponed to {0}", "Отложено за {0}"), ["h.skipped"] = ("Skipped: {0}", "Пропуснато по твой избор: {0}"), ["h.unskipped"] = ("Restored for tonight", "Върнато за тази нощ"), ["h.cancelled"] = ("Cancelled", "Отказано"), ["h.whenDone"] = ("Will act when the work is done", "Ще действа, щом приключи работата"),
        ["h.missed"] = ("The computer was off or asleep at {0}", "Компютърът е бил изключен или заспал в {0}"), ["h.acted"] = ("{0}", "{0}"), ["h.trial"] = ("Trial: here it would be – {0}", "Проба: тук щеше да има – {0}"), ["h.failed"] = ("Windows refused: {0}", "Windows отказа: {0}"), ["h.stillon"] = ("Still on after 3 minutes – probably a program with an unsaved file", "Още е включен след 3 минути – вероятно програма с незаписан файл"),
        ["d0"] = ("Sunday", "Неделя"), ["d1"] = ("Monday", "Понеделник"), ["d2"] = ("Tuesday", "Вторник"), ["d3"] = ("Wednesday", "Сряда"), ["d4"] = ("Thursday", "Четвъртък"), ["d5"] = ("Friday", "Петък"), ["d6"] = ("Saturday", "Събота"),
        ["trialdone"] = ("Trial: here the computer would act.", "Проба: тук компютърът щеше да действа."),
    };
}
