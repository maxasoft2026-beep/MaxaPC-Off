# MaxaPC-Off

Turns the computer off on a schedule, but waits for important work (Claude Code, downloads, backups, copying, your own programs) to finish first.

- Postpone or skip only tonight: the schedule works again by itself.
- Different time for each day; shut down, restart, sleep or lock.
- The longest waiting time is chosen by the user.
- Trial mode: everything works, but nothing is turned off.

Build: `node build.mjs` (needs .NET 10 SDK, Node.js and Inno Setup 6).

Requires Windows 10/11 x64 and .NET 10 Desktop Runtime.

Tests: `dotnet test tests/MaxaPCOff.Tests`. Set `MAXAPCOFF_DRYRUN=1` to make a real shutdown impossible.
