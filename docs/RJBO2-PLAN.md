# Plan: RJBO2 in die BTCUSDT-Forschung übernehmen

Stand 27. Dezember 2026. Das ist Forschung. Keine Order, kein Hebel, kein Zugriff auf das AI-Subaccount.

Dieser Plan hält die Überlegungen nach dem Abgleich von `AccumuLatata/RJBO2` mit `docs/HYPOTHESEN.md` und dem Exporter. Der aktuelle Stand und die Lesereihenfolge stehen in `docs/STAND.md`. `docs/HYPOTHESEN.md` bleibt die eingefrorene Lesart der alten Stichprobe. Die Vorschläge in Abschnitt 8 sind noch nicht eingefroren. Der Export trägt die neuen Felder. Eingefroren wird erst, wenn die Stichprobe mehrere Tage trägt, und danach nicht an derselben Stichprobe nachgezogen.

## 1. Urteil

RJBO2 ist für diese Forschung das richtige Update. Die alte Hauptausgabe war ein gerichteter Score von 0 bis 100. Ohne Grenze blieb offen, ob ein hoher oder tiefer Wert die obere oder die untere Value Area testet. Genau diese Lücke hat die Kantenregel in H1 gesperrt.

RJBO2 stellt die Frage, die H1 bis H4 brauchen: an der Range-Kante Rotation zurück in die Range, oder Breakout. Scoring beginnt bei Approach, auch wenn der Schluss noch in der Value Area liegt. Boundary folgt der angelaufenen Seite. Fehlende Evidenz fällt aus der Gewichtung. Fehlendes Live-Level-2 wird Unresolved.

Das Update ist noch nicht als Leseregel belegt. Die Live-Tests A bis E vom 25. Dezember 2026 bleiben `not run`. Test C am 27. Dezember 2026 ist ein gemeldeter Session-Wechsel und kein Beleg für H1 bis H4. Die Replay-Fixtures haben kein `RotationComplete` und kein `NewRangeFormed`. Die BTC-M1-Anker bleiben 20 / 39 / 94. Ob die Lesung auf BTCUSDT ausgewogen ist, zeigt erst eine größere Live-Stichprobe.

Der Indikator heißt weiter `RJBO v5`. Linie 0 ist Confidence, Linie 1 ist der Diagnosescore, Linie 5 ist Phase Active, Linie 6 ist BreakoutScore. Seit PR #26 stehen Decision, Phase, Boundary, Decision Marker und Evidence Quality auf den Linien 7 bis 11. Der Exporter erkennt diesen Vertrag am Liniennamen und schreibt die Werte nicht nach `s1Score`, `s2Score` und `zoneActive`. Der aktuelle Stand steht in `docs/STAND.md`.

## 2. Was geprüft wurde

Quelle ist der Code auf RJBO2 `main`, nicht die älteren Sätze in README und User Guide.

| Stelle | Befund |
|---|---|
| `RJBOIndicator` Name | weiter `RJBO v5` |
| Linie 0 | Decision Confidence, `Confidence * 100`, Idle = 0 |
| Linie 1 | Diagnostic Score |
| Linie 5 | Phase Active, 100 wenn Phase nicht Idle |
| Linie 6 | BreakoutScore, Idle = 50 |
| Decision, Phase, Boundary, Marker, EvidenceQuality | seit PR #26 auf den Linien 7 bis 11 |
| `DecisionEngine` nach `50bd81c` | BreakoutScore ab 65 Breakout, bis 35 Rotation, sonst Unresolved. Lower wird nicht noch einmal gespiegelt |
| `RealTimeScorer` | an Lower werden nur Bar Momentum und Migration auf die Breakout-Achse gelegt. TrendBoost wird an Lower umgedreht |
| README und User Guide | sagen noch, ein hoher Diagnosescore sei bullisch und BreakoutScore sei `100 - DirectionalScore`. Das ist der Stand vor dem Fix |
| Session BTC | Wechsel um 00:00 UTC |
| Snapshot | `%LOCALAPPDATA%\RJBO2\Snapshots\`, Schema mit 195 Spalten |
| Kalibrierung | `%LOCALAPPDATA%\RJBO2\Calibration\` |
| Live-Validierung | Tests A bis E vom 25. Dezember `not run`. Test C am 27. Dezember gemeldet, hier nicht neu ausgezählt |

Für den Plan gilt der Code. Hoch auf BreakoutScore heißt Breakout, tief heißt Rotation, an beiden Kanten.

## 3. Was sich gegenüber dem eingefrorenen Plan ändert

| Thema | `docs/HYPOTHESEN.md` | RJBO2 |
|---|---|---|
| Hauptfrage | Score nahe 0 bärisch, nahe 100 bullisch | Decision Rotation, Breakout oder Unresolved |
| Brauchbare Bar | `zoneActive` 100, damals Schluss außerhalb VAH/VAL | Phase Active 100 ab Approach |
| Long / Short | `s1Score` über 75 oder unter 25 | BreakoutScore und Boundary zusammen |
| Neutral | Score zwischen 25 und 75 | Unresolved, oder BreakoutScore zwischen 35 und 65 |
| Fehlende Evidenz | oft als 50 gelesen | Gewicht fällt raus. Fehlendes Live-L2 ist Unresolved |
| Marker | unter 25 VR/SR, über 75 VC/BO | ROT, BRK, RUN, UNC, NRG |
| Kante | gesperrt, weil nicht exportiert | intern vorhanden, weiter nicht exportiert |
| Stufe | S1/S2, `s2Score` unbenutzt | Phase Approach, Probe, Break, Run. Break und Run nutzen den S2-Diagnosepfad |

Unverändert bleiben die Entscheidungsuhr der geschlossenen 1m-Zeile, `complete: true`, Trend Counter auf 5m, Elliott auf 30m, die TDST-Prüfung über `trend.close`, die Risk-Linien und das Verbot, Schwellen an derselben Stichprobe anzupassen.

## 4. Was das Update verbessert

- Die 1m-Lesung kann kommen, bevor der Schluss die Value Area verlässt.
- Boundary macht die gesperrte Kantenregel fachlich prüfbar, sobald sie im Export steht.
- Ein Wert nahe 50 ist seltener eine aufgefüllte Lücke.
- Unresolved trennt eine unsichere Bar von einer neutralen Richtung.
- Die BTC-Uhr um 00:00 UTC passt zum 24/7-Markt.
- Lernen folgt erst nach `RotationComplete`, `FailedBreak` oder `NewRangeFormed`. History trainiert die Live-Gewichte nicht.
- Der Fix vom 26. Dezember legt Lower auf dieselbe Breakout-Achse wie Upper. Upper und Lower heben sich dadurch nicht auf.

## 5. Was das Update nicht löst

- Die BTC-Anker sind unverändert. Eine bessere Balance auf BTCUSDT ist nicht gezeigt.
- Ohne exportierte Boundary bleibt Rotation an VAL und Rotation an VAH dieselbe Decision.
- History-Bars sind nie `Full`. Eine nachgeladene Historie ist keine Live-Stichprobe.
- Fehlt der DOM-Snapshot der geschlossenen Bar, ist die Decision Unresolved. Wenn Bybit Level 2 auf der 1m-Kerze oft fehlt, bleibt wenig zählbare Bestätigung.
- Approach auf BTC M1 nutzt `ToleranceTicks` 20. Bei Tickgröße 0,1 sind das 2 Preis-Einheiten. Ob dieses Band auf BTCUSDT zu eng oder zu weit ist, ist ungemessen. Der Wert wird in diesem Plan nicht geändert.
- Partial senkt die Confidence mit 0,6, kann aber weiter Breakout oder Rotation sein. Ob Partial zählen darf, muss vor dem Einfrieren feststehen.
- Die Doku von RJBO2 widerspricht dem Code auf der Lower-Seite. Wer die Doku liest, dreht die untere Kante falsch.

## 6. Reihenfolge

Kein späterer Schritt beginnt, bevor der vorherige abgenommen ist.

1. Erledigt: der Exporter liest die alten Linien nicht mehr als RJBO2-Score.
2. Erledigt: RJBO2 PR #26 hängt die Linien 7 bis 11 an. Linien 0 bis 6 bleiben.
3. Erledigt: der Exporter schreibt die RJBO2-Felder unter eigenen Namen.
4. Erledigt für den Start: nach dem 1-Bar-Fix beginnt die saubere Stichprobe bei `2026-12-26T22:09:00Z`.
5. Die Verteilung wird weiter gemessen. Die gemeldeten 371 Zeilen bis 27. Dezember 2026, 13:57 Wien, reichen nicht. Noch keine Hypothesentreffer.
6. Die Leseregeln aus Abschnitt 8 einfrieren, als neues Dokument neben `docs/HYPOTHESEN.md`.
7. Danach H3 und H1 zählen, H2 und H4 erst wenn die 30m-Motive in der neuen Datei stehen.
8. Entwicklung und späterer Zeitraum getrennt. MFE und MAE erst nach der Signalzählung.

Die alte Stichprobe bleibt geschlossen. Alte `complete`-Zeilen und RJBO2-Zeilen werden nicht gemischt.

## 7. Linienvertrag und Exporter

### 7.1 RJBO2, nur anhängen

Der Indikatorname bleibt `RJBO v5`, damit der bestehende Finder die Instanz weiter findet. Eine zweite Instanz wird nicht gestartet.

| Linie | Name | Wert |
|---:|---|---|
| 0 | Decision Confidence | unverändert |
| 1 | Diagnostic Score | unverändert, nur Diagnose |
| 2 | High Threshold | unverändert |
| 3 | Low Threshold | unverändert |
| 4 | Mid | unverändert |
| 5 | Phase Active | unverändert |
| 6 | Breakout Score | unverändert |
| 7 | Decision | 0 Idle/None, 1 Rotation, 2 Breakout, 3 Unresolved |
| 8 | Phase | 0 Idle, 1 Approach, 2 Probe, 3 Break, 4 Run |
| 9 | Boundary | 0 None, 1 Upper, 2 Lower |
| 10 | Decision Marker | 0 None, 1 ROT, 2 BRK, 3 RUN, 4 UNC, 5 NRG |
| 11 | Evidence Quality | 0 Insufficient, 1 Partial, 2 Full |

Die Codierung ist fest. Der Exporter leitet Decision nicht aus BreakoutScore ab. Confidence 0 bei aktiver Phase kann Unresolved sein, sagt aber weder Boundary noch Partial.

VAH, POC und VAL sind für die Zählung nicht nötig, sobald Boundary exportiert ist. Sie können später als Diagnose dazukommen.

### 7.2 Exporter

Der 1m-Exporter liest die geschlossene Bar auf den Linien 0, 1, 5, 6, 7, 8, 9, 10 und 11.

Neue JSONL-Felder unter `rjbo`:

- `contract`: `rjbo2`, sobald die Liniennamen RJBO2 zeigen. `contractReady` wird erst wahr, wenn Linie 7 bis 11 endliche Codes im erlaubten Bereich sind
- `confidence`
- `diagnosticScore`
- `phaseActive`
- `breakoutScore`
- `decision`
- `phase`
- `boundary`
- `decisionMarker`
- `evidenceQuality`

`s1Score`, `s2Score` und `zoneActive` werden für RJBO2 nicht geschrieben. Eine RJBO2-Zeile ohne die Linien 7 bis 11 ist nicht `complete`. Der Grund steht in `missingReason`.

`complete` verlangt weiter: RJBO gefunden, Orderflow auf der geschlossenen Bar, Elliott veröffentlicht, kein Stand veraltet. Dazu kommt `contractReady`. `complete` verlangt nicht `elliott.contract` und nicht `elliott.source`.

Der alte RJBO bleibt lesbar, wenn Linie 0 `S1 Score` und Linie 5 `Zone Active` heißt. Dann gelten weiter `s1Score` und `zoneActive`, und nur `docs/HYPOTHESEN.md`. Eine RJBO2-Zeile ohne erlaubte Codes auf den Linien 7 bis 11 wird nicht gezählt.

Die Rolle der Charts bleibt: 1m liest RJBO, 5m rechnet Trend Counter, 30m liest Elliott. Trend Counter bleibt unverändert. Elliott-Felder sind additiv (`elliott.contract` `shown-v1`, `elliott.source`); der RJBO2-Linienvertrag ändert sich dadurch nicht. Fenster C (Shown-Stichprobe) gilt ab `T_exporter` `2026-12-30T15:39:51Z`; Trennregel und erste `shown-v1`-Zeile stehen in `docs/STAND.md`.

### 7.3 Abnahme des Exports

Eine geschlossene 1m-Zeile stimmt mit dem RJBO2-Fenster überein:

- Idle: `phase` Idle, `phaseActive` 0, `decision` leer oder None, Confidence 0
- Approach an VAL: `boundary` Lower, `phase` Approach
- Approach an VAH: `boundary` Upper
- fehlendes Live-L2: `evidenceQuality` Insufficient, `decision` Unresolved
- BreakoutScore mindestens 65 bei ausreichender Evidenz: `decision` Breakout
- BreakoutScore höchstens 35 bei ausreichender Evidenz: `decision` Rotation

Die saubere Stichprobe beginnt bei `2026-12-26T22:09:00Z`. Zeilen davor bleiben außerhalb dieser Auswertung.

## 8. Vorgeschlagene Leseregeln, noch nicht eingefroren

Diese Regeln übersetzen H1 bis H4 auf den RJBO2-Vertrag. Sie gelten erst nach dem Einfrieren und nur auf der neuen Stichprobe. Die Schwellen 35 und 65 kommen aus RJBO2 und werden hier nicht neu gewählt. Delta, TDST, Risk-Linien und Elliott bleiben wie in `docs/HYPOTHESEN.md`.

### 8.1 Preisrichtung aus Decision und Boundary

| Boundary | Decision | Lesart für den Preis |
|---|---|---|
| Lower | Rotation | Rückkehr nach oben in die Range |
| Lower | Breakout | Annahme unter VAL, Druck nach unten |
| Upper | Rotation | Rückkehr nach unten in die Range |
| Upper | Breakout | Annahme über VAH, Druck nach oben |
| None | jede | keine Kantenlesart |

### 8.2 Gemeinsame Sperren für eine RJBO-Bestätigung

Keine Bestätigung, wenn eine dieser Bedingungen gilt:

- `complete` ist nicht wahr
- `contract` ist nicht `rjbo2`
- `phase` ist Idle
- `boundary` ist None
- `decision` ist Unresolved
- `evidenceQuality` ist nicht Full
- das Delta-Vorzeichen widerspricht der Trade-Richtung

Partial wird getrennt ausgewiesen und zählt in der Hauptzählung nicht. Idle und Unresolved sind keine Bestätigung und keine Gegenrichtung.

### 8.3 H1. Erschöpfung auf 5m, RJBO bestätigt die Gegenrichtung

Die 5m- und 30m-Bedingungen bleiben. Das Fenster bleibt 1 bis 15 geschlossene 1m-Kerzen.

- Long: `boundary` Lower, `decision` Rotation, `delta` über 0
- Short: `boundary` Upper, `decision` Rotation, `delta` unter 0

Ungültig danach, zusätzlich zu TDST und Risk:

- Long: geschlossene 1m-Kerze mit `boundary` Lower, `decision` Breakout und `delta` unter 0
- Short: geschlossene 1m-Kerze mit `boundary` Upper, `decision` Breakout und `delta` über 0

### 8.4 H2. Laufendes 30m-Motiv, RJBO bestätigt den Fortgang

Die Elliott- und 5m-Bedingungen bleiben.

- Long: `boundary` Upper, `decision` Breakout, `delta` über 0, `rjbo.close` über dem vorherigen `rjbo.close`
- Short: `boundary` Lower, `decision` Breakout, `delta` unter 0, `rjbo.close` unter dem vorherigen `rjbo.close`

### 8.5 H3. 5m-TDST-Schlussbruch, RJBO bestätigt

Das Fenster bleibt dieselbe oder eine der nächsten 1 bis 3 geschlossenen 1m-Kerzen. `tradeCount` bleibt über 0.

- Long: `boundary` Upper, `decision` Breakout, `delta` über 0
- Short: `boundary` Lower, `decision` Breakout, `delta` unter 0

Ungültig bleibt der 5m-Schluss zurück auf die andere Seite. Zusätzlich:

- Long: 1m mit `boundary` Upper, `decision` Rotation und `delta` unter 0
- Short: 1m mit `boundary` Lower, `decision` Rotation und `delta` über 0

### 8.6 H4. Ende einer gerichteten 30m-Korrektur

Delta bleibt die Bestätigung. RJBO ist nur Sperre.

- Kein Long, wenn `evidenceQuality` Full ist und die Lesart aus 8.1 nach unten zeigt: Upper mit Rotation, oder Lower mit Breakout
- Kein Short, wenn `evidenceQuality` Full ist und die Lesart aus 8.1 nach oben zeigt: Lower mit Rotation, oder Upper mit Breakout
- Idle, Unresolved und Partial sperren H4 nicht

### 8.7 Was diese Regeln bewusst nicht tun

- Sie lesen den Diagnosescore nicht.
- Sie lesen `s1Score` nicht.
- Sie ändern ApproachTicks, die BTC-Anker und die RJBO2-Schwellen 35 und 65 nicht.
- Sie zählen History-Bars nicht als Live-Bestätigung.

## 9. Einbau auf ALTrading

1. Alten RJBO-Indikator vom 1m-Chart nehmen. RJBO2 bauen und die DLL laden. Nicht beide gleichzeitig auf dem Chart lassen.
2. Timeframe auf 1 lassen. Input 18 bleibt 0, solange der Chart schon 1m ist.
3. `DomSnapshotMode` nicht auf 0 setzen. Ohne DOM-Snapshot der Bar wird die Decision Unresolved.
4. Die Kalibrierung vor dem ersten sauberen Lauf leeren war der Start am 26. Dezember. Danach nicht erneut leeren. PR #28 speichert den Live-Lernstand.
5. Snapshot-Export von RJBO2 darf aus bleiben. Die Forschung liest die JSONL des Exporters.
6. Die drei Exporter-DLLs wie bisher ablegen. Liegt eine alte `Exporter.Core.dll` im `bin`-Ordner der laufenden Quantower-Version, muss dort dieselbe neue Datei liegen. Quantower hat diese Kopie schon einmal statt der Indikator-DLL geladen. Am 27. Dezember 2026 war der Ordner `v1.147.18`.
7. Quantower neu starten. Den Startzeitpunkt der neuen Stichprobe notieren.
8. Die ersten geschlossenen 1m-Zeilen gegen das RJBO2-Fenster halten, nach Abschnitt 7.3.

## 10. Erste Messung, vor jeder Hypothesenzählung

Nur Zeilen mit `complete: true` und `contract` `rjbo2`, ab dem notierten Start.

Ausweisen, getrennt nach Upper und Lower:

- Anteil Idle, Approach, Probe, Break, Run
- Anteil Rotation, Breakout, Unresolved
- Anteil Full, Partial, Insufficient
- Anteil der Bars mit Trade und mit Delta
- ob Approach an VAL und an VAH überhaupt vorkommt

Wenn Full selten ist, zuerst Level 2 prüfen. Die Hypothesenregeln werden deswegen nicht gelockert.

Die bisherigen Maßstäbe bleiben: mehrere Tage mit Europa- und US-Session. Eine kurze Nacht reicht nicht.

## 11. Was dieser Plan nicht ändert

- Keine Order, kein Hebel, kein AI-Subaccount.
- Trend Counter und Elliott bleiben.
- Die Zeitrahmen bleiben 30m, 5m und 1m.
- `docs/HYPOTHESEN.md` bleibt die eingefrorene Lesart der alten Stichprobe.
- RJBO2-Schwellen, BTC-Anker und ApproachTicks bleiben, bis eine eigene Messung nach dem Einfrieren etwas anderes trägt. Eine solche Änderung gilt dann für eine spätere Stichprobe.

## 12. Stand des Exporters

Der Exporter erkennt den Linienvertrag am Namen. RJBO2-Werte landen nicht mehr in `s1Score`, `s2Score` und `zoneActive`. Seit PR #26 und dem 1-Bar-Fix kann eine RJBO2-Zeile Decision, Phase, Boundary und EvidenceQuality tragen. Der alte RJBO-Vertrag bleibt lesbar, falls dieser Indikator noch auf dem Chart liegt. Die saubere Stichprobe beginnt bei `2026-12-26T22:09:00Z`.

## 13. Nächster Auftrag

Die Stichprobe weiter sammeln. Abschnitt 8 wird erst eingefroren, wenn die Verteilung über mehrere Tage steht. Bis dahin gilt `docs/STAND.md`.
