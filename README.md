<div align="center">

<img src="icon.png" width="120" alt="GPU Guardian" />

# GPU Guardian

**The little app that stopped my RTX 3090 from black screening every time I tried to game.**

![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6)
![Built with](https://img.shields.io/badge/built%20with-C%23%20WinForms-512BD4)
![License](https://img.shields.io/badge/license-MIT-3DE07A)
![Diagnosed and built with](https://img.shields.io/badge/diagnosed%20%26%20built%20with-Claude-D97757)

</div>

---

## TLDR

My gaming PC kept going black screen the second I loaded a game. Turned out my graphics card was pulling too much power under load and tripping itself. This app puts a lid on how much power the card is allowed to draw, and the black screens stopped. One window, a few buttons, done.

---

## The story

For almost a year this drove me up a wall. I would load into a game and every one of my monitors would go pitch black, but the tower stayed ON, fans spinning, audio still going. The only way out was reaching back and flipping the switch on the power supply like a caveman.

I built this thing 3 years ago as a BEAST. RTX 3090, Ryzen 5950x, 64gb of RAM, a 1000w power supply. And here I was, unable to do the one thing I built it for, game. With GPU prices these days I was NOT about to go buy a new card.

So I gave up for a while (real talk) and just gamed on my laptop. Then I got heavy into AI and figured let me throw this whole mess at it. I got Claude, told it my entire problem, brain dumped every detail, and gave it one goal, keep my GPU from pulling too much power when I play.

It pulled my actual crash logs and 31 hours of data straight off my machine. It found the pattern, capped the card at 300 watts, and the black screens STOPPED. Then it turned the whole fix into this app so I never have to touch a command line again.

That is what this repo is.

---

## What it does

- Shows your GPU live, temperature, power draw, the cap, load, fan, and clock speeds, updating every couple seconds
- Caps the card at 300 watts with one button, and keeps it capped even after a restart
- Puts it back to stock, 420 watts, with one button whenever you want
- Records your GPU stats to a file while you play, so you can see exactly what happened if something goes wrong
- Grabs a full set of diagnostic logs into one folder with one button

---

## How it works, in plain English

Think of your graphics card like a car engine. Left alone, my 3090 would floor the gas any time a game asked for more, and past a certain point it would choke and stall. That was my black screen.

A power cap is a governor on that engine. I tell the card do not pull more than 300 watts, ever. It still runs games great, it just is not allowed to redline into the danger zone that kept crashing it. The card is rated up to 420 watts from the factory, so 300 is a comfortable lid that trades a sliver of performance for not crashing at all.

Windows resets that lid every time it reloads the graphics driver, so the app also sets a quiet little reminder that re-applies the cap a few seconds after every startup. Set it once, forget it.

The monitor button is basically a flight recorder, like the black box on a plane. It writes down your temperature and wattage once a second while you play. If anything ever hiccups, the last lines of that file show exactly what the card was doing the moment it happened.

And everything is reversible. Nothing on the card gets permanently changed, no risky flashing, no BIOS edits. Hit Restore and you are back to factory in one click.

---

## Build it

You only do this once.

1. Download this repo, use the green Code button then Download ZIP, then unzip it. Or clone it.
2. Double click `BUILD.bat`

That compiles the app using a compiler that already lives inside Windows, so there is nothing to download and nothing sketchy to trust. It drops a GPU Guardian shortcut on your Desktop.

## Use it

1. Double click GPU Guardian
2. Click Yes on the permission box, it needs that to set the cap and read the logs
3. Watch your card, hit Apply 300W Cap, go play

---

## Under the hood, for the nerds

- Single file C# WinForms app in `GpuGuardian.cs`, written plain enough to compile with the `csc.exe` that ships inside .NET Framework, no Visual Studio needed
- The cap is a standard `nvidia-smi -i 0 -pl 300` call, kept alive by a Windows scheduled task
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
