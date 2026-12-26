# Stand der BTCUSDT-Forschung

Stand 26. Dezember 2026. Das ist Forschung. Keine Order, kein Hebel, kein Zugriff auf das AI-Subaccount.

Dieses Blatt sagt, welches Dokument gilt. Die anderen Dokumente bleiben die Quelle für ihren eigenen Teil. Wo ein älterer Satz diesem Blatt widerspricht, gilt dieses Blatt.

## Was gilt

| Dokument | Gilt für |
|---|---|
| `docs/STAND.md` | aktueller Stand, Lesereihenfolge, was noch fehlt |
| `docs/EXPORTER.md` | wie eine Zeile in `btc-closed.jsonl` entsteht |
| `docs/HYPOTHESEN.md` | eingefrorene Lesart der alten RJBO-Stichprobe mit `s1Score` und `zoneActive` |
| `docs/RJBO2-PLAN.md` | Abgleich mit RJBO2. Abschnitt 8 ist ein Vorschlag und noch nicht eingefroren |

`docs/HYPOTHESEN.md` wird nicht auf RJBO2 umgeschrieben. Die alte Stichprobe bleibt geschlossen.

## Charts

| Chart | Indikator | Rolle |
|---|---|---|
| 1m | RJBO. Der Anzeigename ist weiter `RJBO v5`, auch bei RJBO2 | Zeitpunkt |
| 5m | TD Sequential, Trend Counter | Rahmen oder Zeitpunkt, je Hypothese |
| 30m | Elliott Wave | Verbot, Richtung oder Rahmen, je Hypothese |

Symbol: `BTCUSDT_SWAP` über Bybit V5. Gelesen wird nur `btc-closed.jsonl`. Die Entscheidungsuhr ist die geschlossene 1m-Zeile.

## Welcher RJBO-Vertrag in der Zeile steht

Der Exporter erkennt den Vertrag am Liniennamen.

| `rjbo.contract` | Bedeutung | Zählen |
|---|---|---|
| `rjbo-v5` | alter RJBO. Felder `s1Score`, `s2Score`, `zoneActive` | nur mit `docs/HYPOTHESEN.md`, und nur die alte Stichprobe |
| `rjbo2` | RJBO2. Felder `confidence`, `diagnosticScore`, `phaseActive`, `breakoutScore` | erst wenn `complete` wahr ist und die Linien 7 bis 11 gelesen sind |
| fehlt | Liniennamen unbekannt | nicht zählen |

Bei RJBO2 bleiben `s1Score`, `s2Score` und `zoneActive` leer. Confidence ist kein alter Score.

Solange RJBO2 Decision, Phase, Boundary, Marker und EvidenceQuality nicht auf den Linien 7 bis 11 veröffentlicht, ist eine RJBO2-Zeile nicht `complete`. `missingReason` nennt diesen Grund.

Alte Zeilen mit `s1Score` und neue Zeilen mit `contract: rjbo2` werden nicht gemischt.

## Was noch fehlt

1. RJBO2 hängt die Linien 7 bis 11 an: `Decision`, `Phase`, `Boundary`, `Decision Marker`, `Evidence Quality`.
2. Eine Live-Zeile zeigt dieselben Werte wie das RJBO2-Fenster.
3. Danach werden die Leseregeln aus Abschnitt 8 von `docs/RJBO2-PLAN.md` eingefroren, als neues Dokument.
4. Erst auf der neuen Stichprobe wird gezählt. Schwellen werden nicht an derselben Stichprobe nachgezogen.

Die RJBO2-README und der User Guide beschreiben die untere Kante noch mit dem Stand vor dem Fix vom 26. Dezember 2026. Für die Forschung gilt der Code: hoher BreakoutScore heißt Breakout, tiefer BreakoutScore heißt Rotation, an beiden Kanten.

## Was ein Leser nicht tun darf

- Keine Order, kein Hebel, kein Zugriff auf das AI-Subaccount.
- Keine Regel aus `s1Score` auf eine RJBO2-Zeile anwenden.
- Abschnitt 8 von `docs/RJBO2-PLAN.md` nicht als eingefrorene Regel lesen.
- Keine Schwelle ändern, weil eine kurze Stichprobe so aussieht.
