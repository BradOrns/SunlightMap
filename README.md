# SunlightMap

See where it’s daylight, where night is falling, the present location of the Sun and Moon, and what time it is in up to three cities. SunlightMap is a resizable Windows 11 desktop widget that updates every minute using your PC’s clock. It runs offline without any installer or account.

**[Download SunlightMap for Windows 11](https://github.com/BradOrns/SunlightMap/releases/latest/download/SunlightMap.zip)** · [Releases](https://github.com/BradOrns/SunlightMap/releases)

![SunlightMap showing the day and night boundary, Sun, Moon, and local clocks for Leander, London, and Tokyo](sunlight-map.png)

## Get started

1. Extract `SunlightMap.zip` to a folder you want to keep and double-click `Sunlight.exe`.
2. Click a city name below the map. Type a city or country, then click a result or use the arrow keys and press **Enter**.
3. Drag the map to move the widget. Hold **Ctrl** and scroll the mouse wheel to resize it.
4. Right click over the map to check mark any of these features:
   [✔] Start with Windows
   [_] Always on Top
   [_] 24-hour clocks
5. Left click on any city's name to change it. 
   
Each clock’s colored dot matches its map pin. The clock shows local time, date, and UTC offset, including daylight saving time where applicable. To remove a clock, clear its city name and press **Enter**. Press **Esc** to cancel an edit.

## Explore the map

| Hover over | What you’ll see |
| --- | --- |
| City pin | Sunrise and sunset for that city’s local date, or an indication of midnight sun or polar night |
| Sun | Latitude and longitude of the point where the Sun is directly overhead |
| Moon | Phase, percentage illuminated, and coordinates of the point where the Moon is overhead |

The gold curve marks the boundary between day and night. The grid lines are 15° apart. Each step east or west represents one hour of solar time. Use the city clocks for actual time zones.

The Miller cylindrical map extends from 80°N to 72°S. Locations beyond those limits appear at the map edge. The offline index contains 7,284 locations. If your town is missing, choose a nearby city in the same time zone. Sunrise and sunset estimates assume a level horizon and can vary with terrain and atmospheric conditions.

## Window and startup options

**Right-click the map** to toggle **Always on top**, **24-hour clocks**, or **Start with Windows**. The same menu lets you reset the size, minimize the widget, or exit.

On exit, Sunlight Map saves your cities, window position, size, and display preferences in `%LOCALAPPDATA%\SunlightMap\widget.txt`. To restore the defaults, close the widget and delete that file.

**Start with Windows** is off by default. Enabling it creates a shortcut in your Windows Startup folder. Turn it off before moving or deleting the executable, then re-enable it from the new location if desired.

## Build and test

SunlightMap uses C# and Windows Forms. The build script uses the 64-bit .NET Framework compiler included with Windows 11. It embeds the map, city data, and notices in a single executable.

From the source directory, run these commands in Command Prompt.

```bat
build.cmd
Sunlight.exe --test
```

The self-tests check the map projection, solar and lunar calculations, time zones, city selection, tooltips, resizing, and startup shortcut handling. They write `preview.png` to the working directory and use a temporary folder for the shortcut test.

## Data credits

Map outlines and Great Lakes data come from [Natural Earth](https://www.naturalearthdata.com/). The location index uses [city-timezones](https://github.com/kevinroberts/city-timezones) and Windows time zone mappings from [Unicode CLDR](https://cldr.unicode.org/). See [Notices.txt](Notices.txt) for third-party licenses and attribution.

## License

SunlightMap is released under the [MIT License](LICENSE). Third-party data keeps its own terms; see [Notices.txt](Notices.txt).
