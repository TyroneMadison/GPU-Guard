<div align="center">

<img src="icon.png" width="120" alt="GPU Guardian" />

# GPU Guardian

**The little app I built to chase down why my RTX 3090 black screens every time I game.**

![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6)
![Built with](https://img.shields.io/badge/built%20with-C%23%20WinForms-512BD4)
![License](https://img.shields.io/badge/license-MIT-3DE07A)
![Diagnosed and built with](https://img.shields.io/badge/diagnosed%20%26%20built%20with-Claude-D97757)

</div>

---

## TLDR

My gaming PC kept going black screen the second I loaded a game. I first thought the graphics card was pulling too much power, so this app caps it and watches the card live. The cap was not the final answer, see the Update below, but the app's own monitoring is exactly what caught the real cause. This repo is the app plus the whole diagnosis story.

---

## The story

For almost a year this drove me up a wall. I would load into a game and every one of my monitors would go pitch black, but the tower stayed ON, fans spinning, audio still going. The only way out was reaching back and flipping the switch on the power supply like a caveman.

I built this thing 3 years ago as a BEAST. RTX 3090, Ryzen 5950x, 64gb of RAM, a 1000w power supply. And here I was, unable to do the one thing I built it for, game. With GPU prices these days I was NOT about to go buy a new card.

So I gave up for a while (real talk) and just gamed on my laptop. Then I got heavy into AI and figured let me throw this whole mess at it. I got Claude, told it my entire problem, brain dumped every detail, and gave it one goal, keep my GPU from pulling too much power when I play.

It pulled my actual crash logs and 31 hours of data straight off my machine. It found a pattern, capped the card at 300 watts, and the black screens stopped, or so I thought. Then it turned the whole thing into this app so I never have to touch a command line again.

That was the plan. Then came the twist.

---

## Update, the plot twist (July 2026)

Real talk, the power cap was not the fix. I had the 300 watt cap on and everything, and it STILL went black screen mid game. But this time the app was recording, and the flight recorder caught the smoking gun.

At the exact second it died, the card was cool, 67C, and only pulling 245 watts, well under the cap. No heat, no power spike. Then the whole GPU just fell off the PCIe bus. The system reported GPU is lost for 30 straight seconds and I had to hard power off. And it turns out Windows had been quietly logging this same GPU crash for months.

So it was never the power supply, and never heat. Cool card, low watts, still dies. The card itself is intermittently dropping off the bus, which is a hardware or connection level fault. That is a completely different animal than what I thought I was chasing.

**Where it stands now.** I am working a cheapest first fix plan, in order: a clean driver reinstall, reseat and clean the card and the slot, one PCIe power setting, and a single monitor test, with the recorder watching every session. If none of that holds, the card is failing and it becomes replacement time. The app now also copies the crash dumps automatically so the exact fault code can be read next time instead of guessed.

More to come as I work the list. I hope this saves somebody else the month I spent blaming the wrong part.

---

## What it does

- Shows your GPU live, temperature, power draw, the cap, load, fan, and clock speeds, updating every couple seconds
- Caps the card at 300 watts with one button, and keeps it capped even after a restart
- Puts it back to stock, 420 watts, with one button whenever you want
- Records your GPU stats to a file while you play, this is the black box that caught the real problem
- Collects diagnostics, event logs, dxdiag, GPU state, and now copies of the latest crash dumps plus a crash summary, into one folder

---

## How it works, in plain English

Think of your graphics card like a car engine. The power cap is a governor that stops it pulling more than 300 watts. That was a reasonable first guess, and it is still worth having because it lowers stress on the card, but it turned out the engine was not the problem.

The monitor button is the important one. It is a flight recorder, like the black box on a plane, writing down temperature and wattage once a second while you play. When the screen went black, the black box showed the card was cool and calm right up to the instant it vanished from the system. That one detail is what flipped the whole diagnosis from a power problem to a hardware one.

Everything the app changes is reversible. Nothing on the card gets permanently altered, no risky flashing, no BIOS edits. Hit Restore and you are back to factory in one click.

---

## Build it

You only do this once.

1. Download this repo, use the green Code button then Download ZIP, then unzip it. Or clone it.
2. Double click `BUILD.bat`

That compiles the app using a compiler that already lives inside Windows, so there is nothing to download and nothing sketchy to trust. It drops a GPU Guardian shortcut on your Desktop.

## Use it

1. Double click GPU Guardian
2. Click Yes on the permission box, it needs that to set the cap and read the logs
3. Watch your card, hit Start Monitoring before you play, and if it ever goes black the recorder will have caught it

---

## Under the hood, for the nerds

- Single file C# WinForms app in `GpuGuardian.cs`, written plain enough to compile with the `csc.exe` that ships inside .NET Framework, no Visual Studio needed
- The cap is a standard `nvidia-smi -i 0 -pl 300` call, kept alive by a Windows scheduled task
- Collect Diagnostics filters the System event log, runs dxdiag and nvidia-smi, and copies the newest minidumps and LiveKernelReports watchdog dumps so the exact bugcheck can be read
- `app.manifest` asks for admin at launch, `app.ico` is the shield and bolt you see on the shortcut

## Requirements

- Windows 10 or 11
- An NVIDIA card, the app talks to nvidia-smi which comes with your driver
- .NET Framework 4.x, already built into Windows

---

## License

MIT, do whatever you want with it, just do not blame me if your mileage differs. See [LICENSE](LICENSE).

## Credit

Diagnosed and built with Claude. If your card is doing the same thing mine did, I hope this helps.
