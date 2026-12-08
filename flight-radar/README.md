# Flight Radar Lite

A bare-bones live flight tracker in one HTML file. No build, no backend, no API key.

**Run it:** open `index.html` in a browser (double-click it), or serve the folder:

```
python -m http.server 8000   # then open http://localhost:8000
```

## What it does

- Shows live aircraft in the current map view, rotated to their heading, refreshed every 10/20/60 s (paused while the tab is hidden).
- Click a plane for callsign, ICAO24 hex, altitude, ground speed, heading, vertical rate, squawk and position, plus its trail since you started watching.
- Find a flight by callsign or hex (within the loaded area).
- Remembers your map position, data source and refresh interval.

## Data sources

Pick one in the header:

| Source | Notes |
|---|---|
| OpenSky Network (default) | Anonymous access has a daily quota; on HTTP 429 switch source. |
| adsb.lol | Community ADS-B feed, radius up to 250 nm around the map centre. |
| airplanes.live | Same format as adsb.lol, ~1 request/second limit. |

If a source returns a network/CORS error from your browser, switch to another.
