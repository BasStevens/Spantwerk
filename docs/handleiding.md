# Handleiding Spantwerk 4.2

[← terug naar de README](../README.md)

## 1. Starten

- Dubbelklik op `Spantwerk.exe`. Je hoeft niets te installeren, want .NET zit erin.
- Het programma werkt op Windows 10 en 11, 64-bit.
- De eerste keer opstarten kan een paar seconden duren.
- Waarschuwt Windows SmartScreen voor een "onbekende uitgever"? Klik dan op *Meer info* › *Toch uitvoeren*.

**Taal:** wissel tussen Nederlands en Engels met de knop **EN | NL** rechtsboven. Dat kan ook op het startscherm of via *Instellingen › Taal*.

## 2. Een spant maken

Op het **startscherm** heb je drie mogelijkheden:

- **Projectsjabloon:** KUBO, Octatube of Mammoet. De eisen uit het SEM1-projectboekje zijn al ingevuld: bouwruimte, vrije ruimtes, grondplaten, lastpunt, massa en maximale doorbuiging.
- **Vakwerkgenerator:** kies een vakwerksoort, de overspanning, de hoogte en het aantal velden.
- **Zelf tekenen:**
  - **Knoop:** klik in het raster. De knoop vangt op het raster, op andere knopen en op hulplijnen.
  - **Staaf:** klik knoop na knoop om ze te verbinden. Houd `Shift` ingedrukt voor stappen van 15°. `Esc` stopt.
  - **Symmetrie (`M`):** alles wat je tekent, wordt gespiegeld in de symmetrielijn.
  - **Autostaven (`A`):** verbindt je knopen automatisch tot een vakwerk.
  - Wil je exacte coördinaten? Gebruik dan *Knoop toevoegen…* en *Staaf toevoegen…*.
  - *Namen opruimen* hernoemt de knopen logisch: S = support (oplegging), T = top (boven), B = bottom (onder), van links naar rechts.

Met `F3` wissel je tussen 2D en 3D. In 3D maakt het programma van het spant twee vlakken met een verband ertussen.

## 3. Opleggingen en lasten

- **Oplegging:** klik een knoop aan en kies scharnier (vast) of rol.
- **Last:** klik een knoop aan en vul de last in, in kN of kg.
- *Analyse › Testlast* zet de projectmassa (standaard 70 kg) op het lastpunt.

Het spant moet **stabiel** zijn. Het programma telt *staven + reacties − 2 × knopen* (in 3D: 3 × knopen). Een uitkomst kleiner dan 0 betekent een mechanisme: voeg dan staven of opleggingen toe.

## 4. Doorrekenen (`F5`)

Je ziet:
- **Staafkrachten:** trek in rood, druk in blauw.
- **Oplegreacties**.
- **Doorbuiging:** de grootste verplaatsing en de verplaatsing op het lastpunt. De norm is standaard maximaal 80 mm.
- **Kleur op benutting:** een heatmap van groen (ruim voldoende) tot rood (kritisch), met een legenda.

Klik op een staaf voor de details: profiel, kracht, benutting en welk mechanisme maatgevend is (vloei, knik, wringknik, stuik, enzovoort).

## 5. Optimaliseren (`F6`)

Elke staaf krijgt het **lichtste profiel** dat sterk genoeg is.

- **Materiaal:** staal DC01 (1 of 1,5 mm) of aluminium 1050A (1, 1,5 of 2 mm).
- **Vormen:** strip, L, U, koker, 2L of 2U.
- **Waar rekening mee wordt gehouden:**
  - veiligheidsfactor;
  - knik;
  - bouten;
  - het formaat van de beschikbare platen (1000 × 500 mm).
- Is een plaat vol, dan verplaatst de optimizer staven naar het andere materiaal.
- Wil je zelf een profiel kiezen? Klik dan op een staaf.

Wat je mag gebruiken, stel je in onder *Instellingen › Platen*.

## 6. Simulatielab

Laat het programma honderden 2D- of 3D-ontwerpen voor een project maken.
- Elk ontwerp wordt geoptimaliseerd en daarna gerangschikt op eigen massa.
- De voortgang zie je live.
- Met de **torsieschuif** zet je de testlast zijwaarts uit het midden. De constructie wordt dan getordeerd met M = F × e, en het verband tussen de vlakken moet dat opnemen.

## 7. Eisen, snijplan en rapport

- **Eisen:** laat per projecteis zien of je ontwerp voldoet.
- **Snijplan:** legt de uitgeslagen stroken op de platen.
- **Rapport:** het rekenrapport, de stuklijst en de zaaglijst. Openen in de browser en met `Ctrl+P` *Opslaan als PDF*.
- **STEP-export:** een 3D-model voor SolidWorks.

## 8. Instellingen

| Instelling | Standaard |
|---|---|
| Veiligheidsfactor | 1,5 |
| Dynamische factor | 1,0 |
| Eigen gewicht meenemen | aan |
| Kniklengtefactor β | 1,0 |
| Max. doorbuiging | 80 mm |
| Bouten per staafeinde | 2 × M4 (8.8) |
| Knoopplaten | 2 mm, 1200 mm² per staafeinde |

Instellingen worden opgeslagen in `%APPDATA%\Spantwerk\settings.json`. Met *Instellingen herstellen* zet je alles terug naar de standaardwaarden.

## 9. Goed om te weten

- De materiaalwaarden zijn **aangenomen minimumwaarden**. Controleer ze met een trekproef.
- De massa van de verbindingen (bouten, knoopplaten) is een schatting.
- Staven worden gerekend als ideale scharnierstaven: alleen trek of druk, geen buiging. Zet lasten daarom altijd op knopen.
- Hoe alles precies wordt berekend, staat in [rekenmodel.md](rekenmodel.md).
