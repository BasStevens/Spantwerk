<p align="center">
  <img src="src/Spantwerk/assets/logo.png" alt="Spantwerk" width="96">
</p>

<h1 align="center">Spantwerk</h1>

<p align="center">
  <b>Vakwerkspanten ontwerpen, doorrekenen en optimaliseren: van schets tot snijplan.</b><br>
  <i>Design, analyse and optimize trusses: from sketch to cutting plan.</i>
</p>

<p align="center">
  Versie 4.2.0 · Windows 10/11 (64-bit) · .NET 8 · WPF · NL / EN
</p>

<p align="center">
  <a href="https://github.com/BasStevens/Spantwerk/releases/latest"><b>⬇️ Download Spantwerk 4.2.0 voor Windows</b></a>
</p>

---

## Downloaden

1. Ga naar **[Releases › Spantwerk 4.2.0](https://github.com/BasStevens/Spantwerk/releases/latest)**.
2. Klik onder *Assets* op **`Spantwerk_4.2.0_win-x64.zip`** (67 MB).
3. Klik met de rechtermuisknop op de zip en kies **Alles uitpakken…**.
4. Dubbelklik op **`Spantwerk.exe`**. Je hoeft niets te installeren.
5. Zegt Windows *"Windows heeft uw pc beschermd"*? Klik dan op **Meer info** › **Toch uitvoeren**.

> De repository is privé: downloaden kan alleen als je op GitHub bent ingelogd.

## Wat is Spantwerk?

Spantwerk is een Windows-programma voor het ontwerpen van lichte vakwerkspanten. Het is gemaakt voor het **SEM1-project** (opdrachten KUBO, Octatube en Mammoet).

Je doet alles in één programma:
- je tekent een spant;
- het rekent uit welke krachten er in elke staaf staan;
- het toetst of elke staaf dat houdt;
- het zoekt per staaf het **lichtste profiel** dat je uit de beschikbare staal- of aluminiumplaten kunt maken;
- het levert een snijplan, een stuklijst, een rekenrapport en een STEP-bestand voor SolidWorks.

## Functies

| | |
|---|---|
| **Tekenen** | 2D en 3D, symmetrielijn, automatische staven, vangen op raster en knopen, ongedaan maken |
| **Sjablonen** | KUBO-, Octatube- en Mammoet-sjablonen met de eisen uit het projectboekje, plus generatoren voor standaardvakwerken |
| **Doorrekenen (F5)** | staafkrachten (trek/druk), oplegreacties en doorbuiging, plus een benuttings-heatmap van groen naar rood |
| **Toetsen** | vloei, knik (Eurocode-knikkrommen), plooien, wringknik, excentrische aansluiting, bouten (afschuiving en stuik), slankheid |
| **Optimaliseren (F6)** | lichtste profiel per staaf in staal DC01 of aluminium 1050A: strip, L, U, koker, 2L, 2U |
| **Platen** | stroken worden op de platen van 1000 × 500 mm gelegd; is een plaat vol, dan schuiven staven naar het andere materiaal |
| **Simulatielab** | honderden 2D- of 3D-ontwerpen genereren, elk optimaliseren en rangschikken op eigen massa; torsieschuif voor een last uit het midden |
| **Uitvoer** | rekenrapport (HTML, af te drukken als PDF), stuklijst, snijplan, STEP-export |

## Snel starten

1. Start `Spantwerk.exe`. Je hoeft niets te installeren.
2. Kies op het startscherm een **projectsjabloon**, of teken zelf: eerst **Knoop**, dan **Staaf**.
3. Zet **opleggingen** en een **last**. *Analyse › Testlast* zet de 70 kg op het lastpunt.
4. Druk op **F5** om door te rekenen en daarna op **F6** om de profielen te optimaliseren.
5. Bekijk de **Eisen**, maak een **Snijplan** en een **Rapport**.

De volledige uitleg staat in de [handleiding](docs/handleiding.md).

## Sneltoetsen

| Toets | Actie | Toets | Actie |
|---|---|---|---|
| `F5` | doorrekenen | `F6` | profielen optimaliseren |
| `F3` | 2D / 3D | `F` | alles in beeld |
| `A` | automatische staven | `M` | symmetrie aan/uit |
| `Ctrl+N` / `O` / `S` | nieuw / openen / opslaan | `Ctrl+Z` / `Y` | ongedaan maken / opnieuw |
| `Del` | selectie verwijderen | `Esc` | stoppen / selecteren |
| `Shift` | staaf tekenen in stappen van 15° | | |

**Muis:**
- wieltje: zoomen;
- rechts of midden slepen: schuiven;
- in 3D: links slepen is draaien.

## Hoe rekent het?

Kort samengevat:
1. Elke staaf is een veer (stijfheidsmethode, *K·u = F*). Zo volgen de staafkrachten en de doorbuiging.
2. Eigen gewicht en verbindingen tellen mee, en alles gaat keer een veiligheidsfactor van 1,5.
3. Per staaf berekent het programma de **benutting**: belasting gedeeld door capaciteit. Onder 1,0 houdt de staaf het.

De volledige uitleg in gewone taal, met alle formules en aannames, staat in [docs/rekenmodel.md](docs/rekenmodel.md).

> **Let op:** de materiaalwaarden zijn aangenomen minimumwaarden. Controleer ze met een trekproef. De massa van de verbindingen is een schatting; je kunt die zelf invullen onder *Instellingen › Lasten & veiligheid*.

## Bouwen vanuit de broncode

Je hebt de [.NET 8 SDK](https://dotnet.microsoft.com/download) (of nieuwer) op Windows nodig.

```powershell
dotnet build Spantwerk.sln -c Release
```

Eén los exe-bestand maken, zoals de release:

```powershell
dotnet publish src/Spantwerk -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

## Projectstructuur

```
Spantwerk.sln
├─ src/
│  ├─ VakwerkFBD.Core/        rekenmodel, zonder UI
│  │  ├─ Model/               knopen, staven, opleggingen, 3D-spanten
│  │  ├─ Solver/              knopenmethode en stijfheidsmethode
│  │  ├─ Sterkte/             materialen, profielen, toets per staaf
│  │  ├─ Design/              lastcombinatie, bouten, optimizer, plaatindeling
│  │  ├─ Project/             eisen en sjablonen (KUBO / Octatube / Mammoet)
│  │  └─ IO/                  projectbestand (.vwp) en STEP-export
│  └─ Spantwerk/              WPF-applicatie (HelixToolkit voor 3D)
└─ docs/
   ├─ handleiding.md          gebruikershandleiding
   └─ rekenmodel.md           het rekenmodel in gewone taal
```

## Instellingen

Instellingen worden opgeslagen in `%APPDATA%\Spantwerk\settings.json`.

## Herkomst van deze code

Deze broncode is met ILSpy teruggezet uit de release-build van versie 4.2.0. Daardoor ontbreken de oorspronkelijke commentaarregels, en lokale variabelen hebben automatische namen (`num`, `num2`, …). De oplossing bouwt zonder fouten.
