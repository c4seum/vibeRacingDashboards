<p align="center"><img src="assets/logo.png" alt="vibeRacingDashboards logo" width="160"></p>

# vibeRacingDashboards

iRacing dashboards for a second screen. Each dashboard has its own window or its own screen.

> **Beta.** It works, but it has not been used in many real races yet.

![Overview with the demo race](src/vibeRacingDashboards/Previews/overview.png)

| Dashboard | What is on it |
|---|---|
| **Overview** | Standings per class, relative, map, fuel, the cars ahead and behind you, weather, tires and pedals |
| **Standings** | All classes with license, iRating, times, tires and pit stops, and the pace and fastest laps of your class |
| **Strategy** | Fuel, use per lap, where you come out after a stop, the pace of your class and your own laps |
| **Track** | Large map, relative, radar, traffic, flags and corner speeds |
| **Car** | Gear, speed, pedals, delta, sectors, tires, corners and lap times |
| **Driving** | For a small screen at your wheel; switches between race, qualifying and pit by itself |

Cars are shown by number, position, class and brand, never by the name of the driver.

## Install

Download `vibeRacingDashboards-Setup-<version>.exe` from the [latest release](https://github.com/c4seum/vibeRacingDashboards/releases/latest) and start it. It needs no admin rights. There is also a portable zip.

- Windows 10 or 11, 64-bit. Nothing else to install.
- The app isn't code-signed, so Windows may show "Windows protected your PC". Click *More info* and then *Run anyway*.
- **New versions:** the list tells you when there is one, with a button to the download page. The app looks when it starts and twice a day, never during a race. Nothing is downloaded or installed by itself.
- Want overlays on top of iRacing too? [vibeRacingHub](https://github.com/c4seum/vibeRacingHub) has both in one program.

## Use

- **List:** open or close a dashboard and choose its screen. The dashboards that were open come back the next time; the list then waits in the taskbar.
- **Closing the list** closes all dashboards.
- **On a dashboard:** right-click for the menu, `F11` or a double click for full screen. On Driving, `0` to `3` choose a page.
- **Demo race:** turn it on in the list to see everything without iRacing.
- **Map:** it appears after your first clean lap on a track and is kept.
- **Tires:** iRacing only measures wear and temperature in the pits. The tile says which lap the numbers are from.

Building it yourself: see [docs/ontwikkelen.md](docs/ontwikkelen.md) (Dutch).

vibeRacingDashboards is an independent hobby project and is not affiliated with iRacing.
