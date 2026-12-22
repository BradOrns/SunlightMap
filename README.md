# SunlightMap

SunlightMap is a lightweight (749 KB), resizable Windows 11 desktop widget packaged as a single, zero-dependency, portable app, written in C#. It displays daylight and darkness across the globe, the current positions of the Sun and Moon, the Moon’s phase, and local times in up to three cities of your choice. It updates every minute using your PC’s clock and remembers your selected cities, window position, and size. No installation, account, or internet connection needed!

**[Download SunlightMap v1.0.5 for Windows 11](https://github.com/BradOrns/SunlightMap/releases/download/v1.0.5/SunlightMap_v1.0.5.zip)** · [Releases](https://github.com/BradOrns/SunlightMap/releases)

![SunlightMap showing the day and night boundary, Sun and Moon paths, and local clocks for Austin, Tbilisi, and Sydney](sunlight-map.webp)

The artwork adapts as you resize the widget. Below 800 pixels wide, the Sun and Moon use simple, high-contrast shapes. From 800 through 1,200 pixels, shading and lunar seas appear. Above 1,200 pixels, the Moon also shows craters and faint rays around Tycho.

## Why Choose SunlightMap?

- **One file.** A single `SunlightMap.exe`. No installer, account, runtime download, or internet connection.
- **A widget, not a wallpaper.** It floats on the desktop. You can move it, resize it, and keep it on top of other windows.
- **Sun and Moon.** It shows the points where the Sun and Moon are directly overhead, the Moon phase, and the percentage of the Moon that is lit.
- **Sun and Moon times.** Hover over a city pin to see sunrise, sunset, moonrise, and moonset for that city’s local date.
- **Offline city search.** Select from 7,284 cities and countries. Clocks include daylight saving time.

## Get started

1. Extract `SunlightMap_v1.0.5.zip` to a folder that you will keep.
2. Double-click `SunlightMap.exe`.
3. If Windows shows “Windows protected your PC,” click **More info**, then click **Run anyway**.
4. Click a city name below the map.
5. Type a city or country name.
6. Click a result, or use the arrow keys and press **Enter**.
7. Drag the map to move the widget.
8. Hold **Ctrl** and turn the mouse wheel to resize the widget. You can also use **Ctrl + Plus** and **Ctrl + Minus**. Press **Ctrl + 0** to reset the size for the current display.
9. Right-click the map to turn on **Start with Windows**, **Always on top**, or **24-hour clocks**.
10. Right-click the map and click **Time warp** to move through time with the mouse wheel. See [Time warp](#time-warp).

Each clock’s colored dot matches its map pin. The clock shows local time, date, and UTC offset, including daylight saving time where applicable. To remove a clock, clear its city name and press **Enter**. Press **Esc** to cancel an edit.

## Explore the map

| Hover over | What you’ll see |
| --- | --- |
| City pin | Local sunrise, sunset, moonrise, and moonset in your selected 12- or 24-hour format |
| Sun | Latitude and longitude of the point where the Sun is directly overhead |
| Moon | Phase, percentage illuminated, and coordinates of the point where the Moon is overhead |

Moonset can occur before moonrise on the same date. **None today** means that event does not occur on the displayed date. During midnight sun or polar night, the tooltip still lists the Moon’s times.

**Sun and Moon paths** are on by default. The pale gold dashed line follows the point where the Sun is directly overhead. The silver dashed line does the same for the Moon. Each track covers the previous and next 12 hours. Arrowheads mark one-hour intervals and point in the direction of travel. They become smaller and fainter as you shrink the widget.

Right-click the map to toggle **Show Sun’s path** or **Show Moon’s path** independently--which is useful for educational purposes and demonstrating that the Moon's orbit is not in line with the Sun's path across the globe. The widget remembers both choices.

The gold curve marks the boundary between day and night. The grid lines are 15° apart. Each step east or west represents one hour of solar time. For clock time, use the city clocks.

The Miller cylindrical map extends from 80°N to 72°S. Locations beyond those limits appear at the map edge. If your town is missing from the 7,284 locations, choose a nearby city in the same time zone. Rise and set estimates assume a level horizon and can vary with terrain and atmospheric conditions.

## Time warp

Time warp lets you move the map forward or back in time. Use it to show how the Sun and Moon move along their paths.

1. Right-click the map and click **Time warp**.
2. Turn the mouse wheel away from you to move forward one hour for each notch. Turn it toward you to move back.
3. Hold **Shift** and turn the wheel to move one day for each notch. Over about 27 days, the Moon’s path moves north and south. The Sun’s path moves much less.
4. To play the map like a video, right-click and click **Play**, or press **Space**. One second shows one hour. While it plays, turn the wheel to go faster, slower, or in reverse, up to one day each second.
5. To return to the current time, click **Now** at the top of the map, or press **Home**.
6. To stop Time warp, right-click and click **Time warp** again, or press **Esc**.

While Time warp is on, the clocks are violet and a banner at the top of the map shows how far you are from the current time. The clocks, dates, and city pin tooltips all show the warped time. **Left** and **Right** arrow keys also move one hour, or one day with **Shift**. **Ctrl** and the wheel still resize the widget. SunlightMap always starts at the current time, and does not save Time warp.

## Window and startup options

The right-click menu also has **Increase size**, **Decrease size**, **Reset size**, **Minimize**, and **Exit**.

SunlightMap saves city and display choices immediately and saves window position and size after a half-second pause. Settings are stored in `%LOCALAPPDATA%\SunlightMap\widget.txt`. To restore the defaults, close the widget and delete that file.

**Start with Windows** is off by default. Enabling it creates a shortcut in your Windows Startup folder. Turn it off before moving or deleting `SunlightMap.exe`, then turn it on again from the new location if desired.

## Build and test

SunlightMap uses C# and Windows Forms. The build script uses the 64-bit .NET Framework compiler included with Windows 11, so you do not need Visual Studio or the .NET SDK. It embeds the display scaling manifest, map, city data, and notices in a single executable.

From the source directory, run this command in Command Prompt:

```bat
build.cmd
```

To run the self-tests, run:

```bat
SunlightMap.exe --test
```

The self-tests check the map projection, solar and lunar calculations, path direction and settings, Time warp controls, time zones, city selection, tooltips, resizing, and startup shortcut handling. They write `preview.png`, `preview-warp.png`, and `timing.txt` (Time warp frame times) to the working directory and use a temporary folder for the shortcut test.

## Data credits

Map outlines and Great Lakes data come from [Natural Earth](https://www.naturalearthdata.com/). The location index uses [city-timezones](https://github.com/kevinroberts/city-timezones) and Windows time zone mappings from [Unicode CLDR](https://cldr.unicode.org/). See [Notices.txt](Notices.txt) for third-party licenses and attribution.

## License

SunlightMap is released under the [MIT License](LICENSE). Third-party data keeps its own terms; see [Notices.txt](Notices.txt).
