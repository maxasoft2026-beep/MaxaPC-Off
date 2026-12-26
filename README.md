# MaxaPC-Off

**English** · [Български](#български)

Free, open-source Windows program that turns the computer off on a schedule, but first waits for important work to finish.

- **Licence:** MIT · **Publisher:** MaxaSoft (Ognyan Zdravkov) · signed with a Certum Open Source Code Signing certificate
- **Website:** https://maxasoft.app/en/windows/maxapc-off/
- **Requires:** Windows 10 / 11 (64-bit), [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (x64)

## Features

- **Waits for the work** – downloads and uploads, copying, MaxaBackup, Windows updates, a full-screen film, a remote connection, a virtual machine or a program you choose. The program never stops them; it waits.
- **Only for tonight** – “Postpone” and “Not tonight” apply once. The next day the schedule works again by itself.
- **A different time for each day**; shut down, restart, sleep or lock.
- **When the work is done** – one button turns the computer off as soon as the chosen work finishes.
- **A limit for the waiting** – 30 minutes by default; you choose the limit, or none, and what happens after it.
- **Claude Code** – its processes use almost no CPU while it works, so the last record in its log is used to see whether a task is finished.
- **Warning** 5 minutes earlier, history, trial mode, 21 languages.
- **Quiet automatic updates** – one small check a day; only a file signed by MaxaSoft is installed, with automatic return to the previous version if the new one does not start.

## Good to know

- Without “Close programs by force” Windows may stop the shutdown because of an unsaved file, and the computer stays on.
- A time that passes while the computer is off or asleep is skipped, so the computer never turns off right after you start it.
- The ordinary Claude chat (browser or app) cannot be recognised.
- The program is new, so Windows SmartScreen may show a warning although the installer is signed. Check that the publisher is “Open Source Developer OGNYAN GEORGIEV ZDRAVKOV” and choose “More info” → “Run anyway”.

## Privacy

No telemetry and no account. Once a day the program asks maxasoft.app for a new version and sends only its name and version. The Claude Code log is only read on your computer; the conversations are not kept or sent.

## How it is built

- `src/MaxaPCOff.Core` – the schedule, what is working now, turning off, updates.
- `src/MaxaPCOff.App` – the window (WPF); the texts are in `i18n`.
- `node build.mjs` – tests, program and installer (.NET 10 SDK, Node.js, Inno Setup 6 or 7). The last step signs the update file and needs the private key of MaxaSoft, which is not in this repository.
- Set `MAXAPCOFF_DRYRUN=1` to make a real shutdown impossible while testing.

---

## Български

Безплатна програма за Windows с отворен код, която изключва компютъра по график, но първо изчаква важната работа да приключи.

- **Лиценз:** MIT · **Издател:** MaxaSoft (Огнян Здравков) · подписана със сертификат Certum Open Source Code Signing
- **Сайт:** https://maxasoft.app/windows/maxapc-off/
- **Изчаква** сваляне и качване, копиране, архивиране, обновяване на Windows, филм на цял екран, отдалечена връзка, Claude Code или програма по ваш избор.
- **„Отложи“ и „Тази нощ не“** важат еднократно; на следващия ден графикът работи пак сам.
- **Граница на изчакването** – по подразбиране 30 минути, по ваш избор.
- **SmartScreen** – програмата е нова и Windows може да покаже предупреждение. Проверете издателя „Open Source Developer OGNYAN GEORGIEV ZDRAVKOV“ и изберете „Повече информация“ → „Изпълни въпреки това“.
- **Поверителност** – без телеметрия и без регистрация. При проверката за обновление се изпращат само името и версията.
