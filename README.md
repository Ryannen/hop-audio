<p align="center"><img src="docs/icon.png" width="128" alt="Hop icon"></p>
<h1 align="center">Hop</h1>
<p align="center">Connect AirPods to a Windows PC. For real.</p>
<p align="center"><img src="docs/hop.gif" width="400" alt="Hop pairing, connecting and following the AirPods in and out of your ears"></p>

Hop is an app I made to (actually) connect AirPods to a Windows PC.

I had already tried other apps, but I always had problems and they never worked the way I wanted. The AirPods disconnected for no apparent reason, the microphone didn't work, and other times I just couldn't connect them at all, with clunky procedures.

I tried to recreate an experience that's as smooth as possible, both when switching between input/output devices on Windows and between Apple devices. Of course it's hard to get the same immediacy, and there may still be some friction.

## An app with an obsession

Pair your AirPods once. From then on, Hop wants just one thing: to have them connected and working.

- **Obsessed with staying connected.** Type, move the mouse, wake the PC or open the lid, and Hop goes and gets your AirPods, even if your iPhone is playing music. It only lets go when you click **Disconnect** or lock the PC, and it leaves phone calls alone.
- **Obsessed with your ears.** Left, right or both: Hop shows which AirPods you're wearing. Take one out and the sound moves to the PC. Put it back and it returns.
- **Obsessed with speed.** Choose the AirPods microphone in the app you call with and you're in call mode. Hang up and full quality is back in a few seconds. A small microphone shows when you're in a call.
- **Obsessed with simplicity.** No button unless you need it. Your AirPods, their battery, where the sound goes. That's it.
- **Obsessed with your PC, whatever it is.** It checks how well your Bluetooth handles calls. If it can do better, it finds the right driver for your adapter and installs it with one click. If it can't, it tells you.
- **Obsessed with never leaving you without sound.** When in doubt, the sound stays on. If Hop closes or crashes, it puts everything back as it was.

It works with whatever you use: calls, lessons, browsers, music, videos, games. There's nothing to set up in each app.

Available in English, Italian, French, Spanish, Chinese and Japanese. It follows the language of Windows, or English if yours isn't there yet.

## Install

You need Windows 11 (64-bit) and Bluetooth. Nothing else to install, no administrator rights (only to update the Bluetooth driver, if you want to).

1. Download `Hop.exe` from [Releases](https://github.com/ryannen/hop-audio/releases) and put it in a folder where it can stay.
2. Open it. If Windows says "Windows protected your PC", click **More info**, then **Run anyway**. It happens because the app isn't signed.
3. If your AirPods aren't paired with the PC yet, Hop is already looking for them: just follow the three steps on the screen.

Hop starts with Windows, so your AirPods follow you without opening anything. To let the iPhone take them back too, on the iPhone open **Settings**, tap your AirPods and set **Connect to This iPhone** to **Automatically**.

## Good to know

- So far it's only been tested on my PC, with AirPods Pro 2 (USB-C). It should work with other PCs and other AirPods too, but I can't test them myself: if yours are different, let me know how it goes.
- While an app uses the AirPods microphone, the sound gets worse: 16 kHz mono instead of 48 kHz stereo. It's a Bluetooth limit on Windows, I can't fix it. Hop goes back to full quality as soon as the microphone is free.
- For the best sound during a call too, choose the PC microphone in that app.
- Some apps keep the microphone busy even when you mute yourself. The sound goes back to full quality when the call ends.
- Hop checks the quality of calls on its own: if your PC can do better, during a call it shows **Update Bluetooth…**. You also find it under **⋯ → Support**. Hop also checks by itself about once a month: you can install the update or continue anyway. It looks for a newer driver in Microsoft's catalog, checks that it's certified and made for your adapter, and installs it if you say yes. If there isn't one, it opens a web search for your PC.
- Calls are also louder than music. Adjust the volume once during a call and Hop remembers it. I'm still looking for a better way.
- If a website keeps using the AirPods microphone, choose another one in its settings. Browsers remember the one you picked by hand.
- To keep sound where you want it, Hop can temporarily hide the other outputs in Windows. They come back when you change output, disconnect the AirPods or quit.
- When the AirPods disconnect, music on the PC pauses instead of coming out of the speakers.
- One of your AirPods tells the PC what both are doing, but is only up to date about itself. Take out just the other one while something is playing and Hop can take a minute or two to notice. Play or pause, and it notices at once.
- Battery goes in steps of 10%.

## Found a bug?

Please [report it here](https://github.com/ryannen/hop-audio/issues/new?template=problem.yml), so I can keep improving it. Some problems will probably only come up once more people use it. From the app, **⋯ → Support → Report a Problem…** fills in the technical details for you.

## What Hop changes in Windows

- **Default output**, according to what you choose, and **default microphone**: when the AirPods connect, it stays the PC's.
- **Sound of each app on the AirPods**, turned off while you have one out. Put it back, or quit Hop, and it returns as it was.
- **Visibility of audio devices:** it can hide outputs. Quitting Hop brings them back.
- **Bluetooth driver**, only if you choose to update it. To go back: Device Manager → your Bluetooth adapter → Properties → Driver → Roll Back Driver.
- **Start with Windows.** You can turn it off in **Settings → Apps → Startup**.

## Privacy

This program will not transfer any information to other networked systems unless specifically requested by the user, except for the model of your Bluetooth adapter, to check for a newer driver. There are three cases. **Report a Problem…** opens GitHub in your browser with the technical details already filled in: you see them before sending. **Update Bluetooth…** looks up your Bluetooth adapter's model in Microsoft's catalog, and Hop does the same on its own about once a month, when you open it. If there's no driver, **Search the Web…** opens Google with the models of your adapter and PC, only if you click it. Hop doesn't record anything. It reads the battery, and whether they're in your ears, from the Bluetooth signal your AirPods already broadcast. It never opens the microphone. Settings are kept in the registry, under `HKCU\Software\Hop`.

## Uninstall

1. Right-click the icon near the clock and choose **Quit**.
2. Delete `Hop.exe`. To remove what's left: `reg delete HKCU\Software\Hop /f` and `reg delete HKCU\Software\Microsoft\Windows\CurrentVersion\Run /v Hop /f`

## Build it yourself

```powershell
powershell -ExecutionPolicy Bypass -File src/build.ps1
```

It uses the C# compiler that comes with Windows.

## Want to help?

- **Try it with your AirPods.** I only have one model, so [tell me how it goes](https://github.com/ryannen/hop-audio/issues) with yours.
- **Add or fix a language.** Copy `src/lang/en.txt`, translate it and build: it shows up in the app by itself.
- **Fix something.** Pull requests are welcome, under the same GPLv3 license.

## Code signing policy

Releases aren't signed yet. Hop is going to apply for free code signing provided by [SignPath.io](https://signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- Committers, reviewers and approvers: [ryannen](https://github.com/ryannen)
- Every release is built by GitHub Actions from this repository.
- Privacy policy: see [Privacy](#privacy).

## License

Hop is open source. Copyright 2026 ryannen, [GPLv3](LICENSE): you can use it, change it and share it, as long as what you share stays open under the same license and keeps the credits.

The Hop name and icon aren't part of that (GPLv3, section 7e): if you publish your own version, please give it its own.

If you like Hop, there's a **Donate** button in the app (Bitcoin and Lightning).

Made by ryannen with the help of AI (Claude), no shame in that. Thanks to the OpenPods and LibrePods projects for figuring out the Bluetooth protocol. Hop is an independent project, not affiliated with Apple. AirPods and iPhone are trademarks of Apple Inc.
