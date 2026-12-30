# Hypothesenplan BTCUSDT

Stand 23. Dezember 2026. Das ist Forschung. Keine Order, kein Hebel, kein Zugriff auf das AI-Subaccount.

Elliott in dieser eingefrorenen Stichprobe und alle Elliott-Felder vor `2026-12-30T08:26:00Z` sind der Vorschlag. Hold und Szenario zaehlen erst im Shown-Fenster C ab `T_exporter` `2026-12-30T15:39:51Z` (erste 1m-Zeile Bar-Open >= `2026-12-30T15:42:00Z`, `elliott.contract` gleich `shown-v1`, siehe `docs/STAND.md`). `direction` bleibt die Muster-Richtung, nicht automatisch der uebergeordnete Trend. `reading` ist nicht die Shown-Identitaet.

Die vier Hypothesen unten ersetzen den Bericht des Trading Coach. Dessen Indikatorbeschreibungen bleiben die Quelle. Dessen Long- und Short-Regeln für RJBO sind korrigiert.

## Feste Leseregeln

Nur Zeilen mit `complete: true` zählen. Die Entscheidungsuhr ist die geschlossene 1m-Zeile. Der 5m-Stand und der 30m-Stand sind die letzten geschlossenen Stände in derselben Zeile.

RJBO ist nur brauchbar, wenn `rjbo.zoneActive` gleich 100 ist. Außerhalb der Zone setzt RJBO beide Scores auf 50.

Der RJBO-Score ist eine Richtung. Die Spezifikation und der Quickstart sagen: nahe 0 ist bärisch, nahe 100 ist bullisch, 50 ist neutral. 80 bis 100 ist ein Long-Bereich, 0 bis 20 ein Short-Bereich. Die Marker folgen nur dem Score: unter 25 VR oder SR, über 75 VC oder BO. VC und BO sind die Long-Marker. VR und SR sind die Short-Marker.

Bis Grenze und Stufe exportiert sind, gilt nur `rjbo.s1Score`. `rjbo.s2Score` wird nicht verwendet. Fällt der Schluss von S2 zurück nach S1, bleibt die Zone aktiv und der alte S2-Wert stehen.

Ein hoher oder tiefer Score beweist ohne Grenze nicht, ob der Balken die obere oder die untere Value-Area-Kante testet. Einzelne RJBO-Merkmale sind an dieser Kante ausgerichtet, Bar Momentum und TrendBoost bleiben absolut. Regeln, die Ablehnung an einer bestimmten Kante brauchen, sind deshalb gesperrt.

Trend Counter: ein Buy-Setup zählt fallende Schlüsse (`close < close[4]`). Ein Sell-Setup zählt steigende Schlüsse. Buy Setup 9 und Buy Countdown 13 sind Erschöpfung nach unten. Sell Setup 9 und Sell Countdown 13 sind Erschöpfung nach oben. Für TDST-Prüfungen gilt `trend.close`, nicht `triggerClose`.

Elliott: `direction` ist die Richtung des Musters, nicht automatisch der übergeordnete Trend. Der implizite Trend wird aus Familie und Richtung abgeleitet:

- Impulse, ContractingDiagonal, ExpandingDiagonal: bullisch bedeutet Aufwärtstrend, bärisch bedeutet Abwärtstrend.
- Zigzag, RegularFlat, ExpandedFlat, RunningFlat, DoubleZigzag, TripleZigzag: bullisch bedeutet Abwärtstrend, bärisch bedeutet Aufwärtstrend.
- ContractingTriangle, BarrierTriangle, ExpandingTriangle, DoubleThree, TripleThree: neutral.

`invalidationPrice` gleich null ist bei DoubleThree, TripleThree, DoubleZigzag und TripleZigzag der Normalfall. Solche Lesarten liefern keinen Preis-Stop.

## Was der heutige Export schon trägt

Mit den heutigen Feldern prüfbar:

- `rjbo.s1Score`, `rjbo.zoneActive`, `rjbo.delta`
- `trend.close`, Setup, Countdown, Recycle, aktive TDST-Linien, aktive Risk-Linien
- Elliott-Familie, Richtung, Phase, Status, Invalidierungspreis

Noch nicht prüfbar:

- RJBO-Grenze oben oder unten
- RJBO-Stufe S1 oder S2
- ein frischer S2-Score
- RJBO-Diagnose wie `OrderflowFeatureCount` und `DriftStatus`. Die steht im RJBO-Snapshot, nicht in dieser Datei.

`activeRiskBuy` gilt nach Buy Countdown 13, `activeRiskSell` nach Sell Countdown 13, jeweils bis `EndBar`. `riskPrice` und `riskDirection` sind die zuletzt begonnene dieser beiden Linien.

## Gemeinsame Sperren

Kein Trade, wenn eine dieser Bedingungen gilt:

- `complete` ist nicht wahr
- `rjbo.zoneActive` ist 0
- `rjbo.s1Score` liegt zwischen 25 und 75, außer eine Hypothese sagt ausdrücklich etwas anderes
- das Delta-Vorzeichen widerspricht der Trade-Richtung
- Elliott zeigt ein laufendes Gegenmotiv mit vorhandenem Invalidierungspreis, und die Hypothese nutzt Elliott als Verbot

## H1. Erschöpfung auf 5m, RJBO bestätigt die Gegenrichtung

Elliott auf 30m: Verbot. Trend Counter auf 5m: Rahmen. RJBO auf 1m: Zeitpunkt.

Long:

- Elliott zeigt kein laufendes bärisches Motiv. Laufend heißt `phase` ist nicht `Complete`, Familie ist Impulse, ContractingDiagonal oder ExpandingDiagonal, `direction` ist Bearish, `invalidationPrice` ist gesetzt.
- Auf der letzten geschlossenen 5m-Kerze, oder innerhalb der letzten 3 geschlossenen 5m-Kerzen ohne Gegen-Setup dazwischen, gilt `setupDirection` Buy und `setupNumber` 9, oder `countdownDirection` Buy und `countdownText` `13`.
- Wenn `activeTdstSupport` gesetzt ist, liegt `trend.close` auf oder über diesem Support.
- Auf der geschlossenen 1m-Kerze: `zoneActive` 100, `s1Score` über 75, `delta` über 0.

Short:

- Elliott zeigt kein laufendes bullisches Motiv derselben Art.
- Sell Setup 9 oder Sell Countdown 13 im selben 5m-Fenster.
- Wenn `activeTdstResistance` gesetzt ist, liegt `trend.close` auf oder unter dieser Resistance.
- Auf der geschlossenen 1m-Kerze: `zoneActive` 100, `s1Score` unter 25, `delta` unter 0.

Kein Trade: neutrales RJBO, Zone inaktiv, fehlendes 5m-Ereignis, aktives 30m-Gegenmotiv.

Ungültig danach:

- Long: geschlossener 5m-Schluss unter `activeTdstSupport`, falls der Support noch aktiv ist. Oder geschlossene 1m-Kerze mit `zoneActive` 100, `s1Score` unter 25 und `delta` unter 0.
- Short: geschlossener 5m-Schluss über `activeTdstResistance`, falls die Resistance noch aktiv ist. Oder geschlossene 1m-Kerze mit `zoneActive` 100, `s1Score` über 75 und `delta` über 0.

Long wird ungültig, wenn ein geschlossener 5m-Schluss unter `activeRiskBuy` liegt, falls diese Linie aktiv ist. Short wird ungültig, wenn ein geschlossener 5m-Schluss über `activeRiskSell` liegt, falls diese Linie aktiv ist.

Später zählen: Zahl der 5m-Setup-9 und Countdown-13, Anteil ohne 30m-Verbot, Anteil mit passendem 1m-RJBO binnen 1 bis 15 geschlossenen 1m-Kerzen, danach MFE und MAE bis zur Invalidierung.

Größtes Risiko: Setup 9 ohne Countdown 13 ist in einem starken Trend früh. Ohne Grenze bleibt offen, an welcher Value-Area-Kante der RJBO-Score entstand.

## H2. Laufendes 30m-Motiv, 5m verbietet Erschöpfung, RJBO bestätigt

Elliott auf 30m: Richtung. Trend Counter auf 5m: Verbot. RJBO auf 1m: Bestätigung.

Long:

- Familie ist Impulse, ContractingDiagonal oder ExpandingDiagonal. `direction` ist Bullish. `phase` ist nicht `Complete`. `status` ist `Confirmed`. `invalidationPrice` ist gesetzt. `elliott.close` liegt über dem Invalidierungspreis.
- Kein Sell-Setup mit `setupNumber` mindestens 8, kein Sell-Countdown `12`, `+` oder `13`, kein frischer Schluss unter `activeTdstSupport`.
- 1m: `zoneActive` 100, `s1Score` über 75, `delta` über 0, `rjbo.close` über dem vorherigen `rjbo.close`.

Short:

- Dieselbe Motivfamilie, `direction` Bearish, `phase` nicht `Complete`, `status` `Confirmed`, `invalidationPrice` gesetzt, `elliott.close` unter dem Invalidierungspreis.
- Kein Buy-Setup mit `setupNumber` mindestens 8, kein Buy-Countdown `12`, `+` oder `13`, kein frischer Schluss über `activeTdstResistance`.
- 1m: `zoneActive` 100, `s1Score` unter 25, `delta` unter 0, `rjbo.close` unter dem vorherigen `rjbo.close`.

Kein Trade bei DoubleThree, TripleThree, DoubleZigzag, TripleZigzag, Dreiecken, `invalidationPrice` null, `status` Developing, aktivem 5m-Verbot oder neutralem RJBO.

Ungültig: geschlossener Schluss jenseits von `invalidationPrice`, Wechsel der 30m-Familie oder Richtung weg vom Motiv, 5m-TDST-Schlussbruch gegen die Richtung.

Später zählen: bestätigte 30m-Motive, Anteil ohne 5m-Verbot, Anteil mit RJBO-Bestätigung, Verlauf bis Invalidierung oder 5m-Setup-9.

Größtes Risiko: `Confirmed` braucht auf 30m erst die ZigZag-Gegenbewegung. Ein Teil des Motivs kann dann schon gelaufen sein.

## H3. 5m-TDST-Schlussbruch, RJBO bestätigt

Elliott auf 30m: kein Beitrag. Trend Counter auf 5m: Zeitpunkt. RJBO auf 1m: Bestätigung.

Long:

- Auf der vorherigen geschlossenen 5m-Kerze war `activeTdstResistance` gesetzt. Auf der aktuellen geschlossenen 5m-Kerze ist `activeTdstResistance` null. `trend.close` liegt über dem vorherigen Resistance-Preis.
- Ein bloßes Ersetzen der Linie durch ein neues Setup 9 zählt nicht. Dann bleibt eine Resistance gesetzt, oder der Schluss liegt nicht über dem alten Preis.
- Auf derselben oder einer der nächsten 1 bis 3 geschlossenen 1m-Kerzen: `zoneActive` 100, `s1Score` über 75, `delta` über 0, `tradeCount` über 0.

Short:

- Vorherige `activeTdstSupport` gesetzt, aktuelle `activeTdstSupport` null, `trend.close` unter dem vorherigen Support-Preis.
- 1m: `zoneActive` 100, `s1Score` unter 25, `delta` unter 0, `tradeCount` über 0.

Kein Trade ohne diesen Schlussbruch, bei inaktiver Zone, bei neutralem Score oder bei gegenläufigem Delta.

Ungültig: geschlossener 5m-Schluss zurück auf die andere Seite des gebrochenen Preises. Oder geschlossene 1m-Kerze mit `zoneActive` 100 und RJBO gegen die Trade-Richtung, also Long-Ungültigkeit bei `s1Score` unter 25 und `delta` unter 0, Short-Ungültigkeit bei `s1Score` über 75 und `delta` über 0.

Später zählen: echte TDST-Schlussbrüche, getrennt von Neu-Setzungen, Anteil mit RJBO-Bestätigung, Fehlausbruch gegen Durchlauf.

Größtes Risiko: ohne 30m-Rahmen können 5m-Brüche in einer Seitwärtsphase am nächsten Strukturpunkt scheitern.

## H4. Ende einer gerichteten 30m-Korrektur

Elliott auf 30m: Rahmen. Trend Counter auf 5m: Zeitpunkt. RJBO auf 1m: Bestätigung über Delta, Score nur als Sperre.

Long:

- Familie ist Zigzag, RegularFlat, ExpandedFlat oder RunningFlat. `direction` ist Bearish. Das impliziert Aufwärtstrend. `phase` ist `Complete`. `status` ist `Confirmed`. `invalidationPrice` ist gesetzt. `elliott.close` liegt über dem Invalidierungspreis.
- Auf einer der letzten geschlossenen 5m-Kerzen: Buy Setup 9, Buy Countdown 13, oder ein frischer Wechsel auf Sell Setup 1 nach dem Flip.
- 1m: `delta` über 0 auf mindestens zwei aufeinanderfolgenden geschlossenen 1m-Kerzen. Kein Long, wenn `zoneActive` 100 und `s1Score` unter 25.

Short:

- Dieselbe Korrekturfamilie, `direction` Bullish, impliziert Abwärtstrend, `Complete`, `Confirmed`, `invalidationPrice` gesetzt, `elliott.close` unter dem Invalidierungspreis.
- Sell Setup 9, Sell Countdown 13, oder frischer Wechsel auf Buy Setup 1.
- `delta` unter 0 auf mindestens zwei geschlossenen 1m-Kerzen. Kein Short, wenn `zoneActive` 100 und `s1Score` über 75.

Kein Trade bei neutralen Familien, bei DoubleZigzag oder TripleZigzag ohne Invalidierungspreis, bei Developing, ohne 5m-Ereignis, oder bei uneinheitlichem Delta.

Ungültig: Schluss jenseits von `invalidationPrice`, Rückkehr der 30m-Lesart zu einem laufenden Gegenmotiv, 5m-TDST-Schlussbruch gegen die Richtung.

Später zählen: abgeschlossene bestätigte Richtungskorrekturen mit Invalidierungspreis, zeitnahes 5m-Ereignis, Verlauf nach der Delta-Bestätigung.

Größtes Risiko: die Schnittmenge ist selten, und nach der ZigZag-Bestätigung liegt der beste Preis oft schon zurück.

## Gesperrte Zusatzregel

H1-Kante bleibt gesperrt, bis der Export Grenze und Stufe enthält. Erst dann darf eine Long-Regel verlangen, dass die Ablehnung an der unteren Value-Area-Kante stattfand, und eine Short-Regel die Ablehnung an der oberen Kante. Diese Regel wird nicht aus dem heutigen Score allein abgeleitet.

## Reihenfolge der Prüfung

Zuerst H3 und H1, weil ihre 5m-Ereignisse auch ohne seltenes 30m-Motiv vorkommen können. H2 und H4 erst zählen, wenn bestätigte Motive oder gerichtete Korrekturen mit Invalidierungspreis in der Datei stehen.

Vor dem Zählen die Regeln in diesem Dokument einfrieren. Schwellen danach nicht an dieselbe Stichprobe anpassen. Feste Vorwärtshorizonte, MFE und MAE, Entwicklung und späterer Zeitraum getrennt. Spread, Gebühren und der Unterschied zwischen BTC/USDT in Quantower und BTCUSDT Perpetual auf Bybit gehören in die spätere Auswertung, nicht in die Signaldefinition.

Die bisherigen rund 82 Minuten Nachthandel reichen für keine dieser Zählungen. Es braucht mehrere Tage mit Europa- und US-Session.

## Export und Indikatoren

Die drei Handelsindikatoren müssen für die vier Hypothesen oben nicht geändert werden. Der Exporter schreibt die aktive Risk-Linie. Grenze, Stufe oder S2 brauchen weiter eine RJBO-Änderung:

Exporter, nötig bevor Grenze, Stufe oder S2 verwendet werden:

- RJBO veröffentlicht Grenze, Stufe und Marker heute nicht auf den Linien. Lesbar sind nur S1 Score, S2 Score und Zone Active.
- Stabile Lösung: RJBO bekommt zusätzliche nur lesbare Linien für Grenze, Stufe, Marker und einen frischen S2-Score. Der Exporter liest diese Linien.
- Ohne diese RJBO-Änderung bleiben H1 bis H4 auf `s1Score` beschränkt. Die gesperrte Kantenregel bleibt gesperrt.

Exporter, sinnvoll, aber für die Forschung auf vollständigen 1m-Zeilen nicht blockierend:

- Eine 5m-Zeile oft `complete: false`, wenn der 5m-Schluss geschrieben wird, bevor der 1m-Schluss denselben Zeitpunkt veröffentlicht hat. Die folgende vollständige 1m-Zeile trägt den neuen 5m-Stand. Die Zählung nutzt diese 1m-Zeilen.

Trend Counter und Elliott bleiben unverändert. Der implizite Elliott-Trend folgt aus Familie und Richtung. Der Exporter rechnet Trend Counter bereits aus der Engine nach.
