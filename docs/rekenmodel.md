# Het rekenmodel van Spantwerk 4.2 in gewone taal

**Bron:** `Spantwerk.exe` 4.2.0 in Downloads. Het rekenwerk zit in Ã©Ã©n ingebouwde bibliotheek, `VakwerkFBD.Core.dll`. Die is uit de exe gehaald en met ILSpy teruggezet naar C#: zie de map `src/VakwerkFBD.Core/`. De exe is daarbij niet gestart. De schermen (`Spantwerk.dll`) zijn niet geÃ«xporteerd, want daar wordt niets uitgerekend.

**Eenheden in de code:** krachten in kN, lengtes van het model in m, doorsneden in mm, spanningen in N/mmÂ² (MPa). Een positieve staafkracht is **trek**, een negatieve is **druk**.

---

## In Ã©Ã©n alinea

Je tekent een spant: knopen, staven, opleggingen en een last. Spantwerk rekent uit hoe hard elke staaf trekt of duwt en hoeveel het spant doorbuigt. Daarna kijkt het per staaf of het gekozen profiel dat houdt: niet vloeien, niet knikken, niet scheuren bij de boutgaten, en de bouten zelf mogen ook niet bezwijken. Het **getal dat telt is de benutting**: belasting gedeeld door wat de staaf kan hebben. Onder 1,0 houdt de staaf het. De optimizer zoekt per staaf het lichtste profiel dat net onder 1,0 blijft. Het moet ook passen op de platen die je voor het project krijgt.

---

## Stap 1: het model (`Model\`)

- Een **spant** (`Truss`) bestaat uit knopen (punten), staven (rechte lijnen tussen twee knopen), opleggingen en lasten. Het werkt in 2D of in 3D.
- **Opleggingen** houden een knoop vast in Ã©Ã©n of meer richtingen (scharnier, rol, enzovoort).
- **Is het spant stabiel?** (`GetDeterminacy`): de app telt *staven + reacties âˆ’ (dimensie Ã— knopen)*.
  - Uitkomst 0: statisch bepaald.
  - Uitkomst groter dan 0: statisch onbepaald (meer staven dan nodig).
  - Uitkomst kleiner dan 0: een mechanisme. Het spant valt dan om.

## Stap 2: krachten in de staven (`Solver\TrussSolver.cs`)

De app heeft twee methodes, allebei bekend uit Mechanica:

1. **Knopenmethode** (`SolveEquilibrium`), voor statisch bepaalde spanten.
   - Per knoop geldt: de som van de krachten is nul, in x, y (en z).
   - Alle knopen samen geven een stelsel vergelijkingen. Dat wordt in Ã©Ã©n keer opgelost met Gauss-eliminatie.
   - Als het niet klopt, zegt de app waarom: "mechanisme" (te weinig staven of steunen) of "geen evenwicht mogelijk".

2. **Stijfheidsmethode** (`SolveStiffness`, *KÂ·u = F*). Deze wordt bij het ontwerpen altijd gebruikt.
   - Elke staaf is een veer met stijfheid **EA/L**: E-modulus Ã— oppervlak Ã· lengte.
   - Alle veren samen vormen Ã©Ã©n grote stijfheidsmatrix K.
   - De vaste richtingen van de opleggingen gaan eruit. Daarna lost de app op hoe ver elke knoop verschuift (u).
   - Uit die verschuivingen volgt de staafkracht: N = EA/L Ã— (hoeveel de staaf langer of korter werd).
   - De reactiekrachten zijn het restant bij de opleggingen.
   - Voordeel: zo krijg je ook de **doorbuiging**, en de methode werkt ook bij statisch onbepaalde spanten.
   - Heeft een staaf nog geen profiel, dan rekent de app met EA = 210 000 kN.

## Stap 3: welke last precies? (`Design\DesignCheck.cs`)

De app rekent twee lastgevallen apart en telt ze daarna op:

- **De opgegeven last**, bijvoorbeeld 70 kg op het lastpunt. Die wordt vermenigvuldigd met de **dynamische factor**, standaard 1,0.
- **Eigen gewicht.** Dit telt alleen mee als het aan staat (standaard aan).
  - Per staaf: oppervlak Ã— lengte Ã— dichtheid Ã— 9,81.
  - De helft van dat gewicht gaat naar elke eindknoop.
  - Daar komt de geschatte massa van de **verbindingen** bij: boutjes (2 per staafeinde) en knoopplaten van 2 mm (alleen bij knopen met 3 of meer staven). Die massa wordt gelijk over alle knopen verdeeld.

Bij de sterktetoets gaat de staafkracht nog keer de **veiligheidsfactor**, standaard **1,5**.

## Stap 4: houdt de staaf het? (`Sterkte\StaafToets.cs`)

Per staaf berekent de app een **capaciteit** (in kN). Welke grens telt, hangt af van trek of druk.

### Bij trek (staaf wordt uitgerekt)
- **Vloeien:** A Ã— fy. Dat is het oppervlak Ã— de vloeigrens.
- **Scheuren bij de aansluiting:** de staaf zit met bouten maar aan Ã©Ã©n kant vast. Daarom draagt niet het hele profiel mee. Er gaat een stuk af voor het boutgat, en er komt een reductiefactor bij (bijv. 0,4 tot 0,7 voor een hoekprofiel). Gerekend met de treksterkte fu Ã· 1,25.
- De **kleinste** van de twee telt.

### Bij druk (staaf wordt ingedrukt)
- **Knik** volgens de Eurocode-knikkromme.
  - De app berekent de slankheid Î»: kniklengte Ã· traagheidsstraal.
  - Daaruit volgt een reductiefactor Ï‡ (tussen 0 en 1). Capaciteit = Ï‡ Ã— A Ã— fy.
  - Hoe slanker de staaf, hoe kleiner Ï‡.
- **Plooien:** dunne wanden kunnen lokaal uitdeuken. Bij dunne profielen geldt dan maar een deel van het oppervlak ("klasse 4", A_eff).
- **Excentriciteit:** de kracht komt via de bouten niet precies in het hart van het profiel binnen. Daardoor buigt de staaf ook nog. Dat verlaagt de knikcapaciteit verder.
  - Voor een hoekprofiel met 2 of meer bouten gebruikt de app een vaste Eurocode-regel (BB.1.2).
- **Wringknik:** open U- en hoekprofielen kunnen ook *draaiend* knikken. De app rekent dat uit en neemt de laagste waarde.

### Slankheidsgrens
- Een drukstaaf mag niet slanker zijn dan Î» = 180, een trekstaaf niet slanker dan 250. Anders keurt de app de staaf af, hoe laag de kracht ook is.

### De bouten (`Design\Connections.cs`)
Per staafeinde (standaard 2 Ã— M4, boutsterkte 800 MPa) controleert de app twee dingen:
- **Afschuiven van de bout:** de bout knipt door.
- **Stuik:** de bout drukt een ovaal gat in de dunne plaat.

De zwakste van die twee is de capaciteit van de aansluiting.

### Het eindoordeel per staaf
- **Benutting** = (|staafkracht| Ã— 1,5) Ã· capaciteit. De hoogste van staaf en bouten telt.
- In het rapport staat **"maatgevend"**: welk faalmechanisme de grens bepaalt (vloei, knik, wringknik, stuik, enzovoort).
- **Lastfactor:** hoeveel keer zwaarder de last mag worden voordat de eerste staaf bezwijkt. De staaf met de laagste lastfactor is **"first to fail"**.
- **Doorbuiging:** de grootste verplaatsing van een knoop, en de verplaatsing op het lastpunt. De grens is standaard 80 mm.

## Materialen (`Sterkte\Materialen.cs`)

Voor het project zijn twee platen ingesteld:

| Materiaal | fy (MPa) | fu (MPa) | E (MPa) | Dichtheid | Diktes |
|---|---|---|---|---|---|
| Staal DC01 | 200 *(voorzichtig gekozen)* | 270 | 210 000 | 7850 kg/mÂ³ | 1 / 1,5 mm |
| Aluminium 1050A-H14 | 85 | 105 | 69 000 | 2705 kg/mÂ³ | 1 / 1,5 / 2 mm |

Aluminium is 3Ã— lichter, maar ook 3Ã— slapper. Bij aluminium is knik dus snel maatgevend. Daarnaast staan er nog gewone constructiematerialen in (S235, S355, aluminium 6082, aluminium 6063).

## Stap 5: optimaliseren (`Design\Optimizer.cs`)

1. **Kandidaten maken.**
   - De app maakt alle profielen die je uit de plaat kunt zetten: strip, hoek, U, koker, 2L, 2U.
   - Maten van 10 tot 60 mm, in stappen van 5 mm, in elke toegestane dikte.
   - Een profiel valt af als de uitgeslagen strook breder is dan de plaat.
   - De kandidaten worden gesorteerd van licht naar zwaar (kg per meter).
2. **Per staaf het lichtste profiel kiezen** dat de toets doorstaat: benutting â‰¤ 1, slankheid ok, bouten ok.
3. **Opnieuw rekenen.** Een ander profiel verandert de stijfheid en het eigen gewicht, dus ook de krachten. De app herhaalt stap 2 en 3, maximaal 6 keer, of tot er niets meer verandert.
4. **Past het op de platen?** (`Nesting.cs`)
   - De app legt alle stroken op de platen van 1000 Ã— 500 mm.
   - Is de staalplaat vol, dan schuift hij de staaf waarvoor dat het minste extra gewicht kost naar aluminium. Andersom kan ook.
5. Dit doet de app voor **elke combinatie van plaatdiktes**. De lichtste geldige uitkomst wint.

Een staaf waarvoor geen enkel profiel sterk genoeg is, komt in de lijst "no solution". Hij krijgt dan het stijfste profiel als noodoplossing.

## Simulatielab en torsie

- **Simulatielab** (`SearchLayouts`): de app maakt honderden spantvormen uit de projectsjablonen (KUBO, Octatube, Mammoet). Vormen die niet in de bouwruimte passen, vallen af. De rest optimaliseert hij parallel op alle processorkernen, en hij laat de 10 lichtste zien.
- **Torsieschuif** (alleen 3D): de last staat een stukje *e* uit het midden. De twee lastknopen krijgen dan elk een ander deel van de last: Â½ âˆ’ e/afstand en Â½ + e/afstand.

---

## Waar je op moet letten

- **De aannames staan vast in de code.**
  - Veiligheidsfactor 1,5, materiaalfactor 1,25 op breuk, 2 Ã— M4-bouten per einde, knoopplaten van 2 mm.
  - De vloeigrens van DC01 is op 200 MPa gezet: voorzichtig.
  - De README zegt zelf al: controleer de materiaalwaarden met een trekproef.
- **Staven zijn ideale scharnierstaven.** Ze dragen alleen trek of druk, geen buiging. Een last midden op een staaf kan het model dus niet aan. Lasten gaan altijd op knopen.
- **Kniklengte** = staaflengte Ã— Î². Standaard is Î² = 1,0 (scharnier aan beide kanten).
- Het rekenmodel is **lineair**. Grote vervormingen en het naknikgedrag van het hele spant zitten er niet in.

## Overzicht van de bestanden

| Map | Wat erin zit |
|---|---|
| `Model\` | knopen, staven, opleggingen, stabiliteitstelling, 3D-spanten |
| `Solver\` | knopenmethode, stijfheidsmethode, Gauss-eliminatie |
| `Sterkte\` | materialen, profielen, de toets per staaf (trek, knik, plooi, wringknik) |
| `Design\` | lastcombinatie, bouttoets, optimizer, plaatindeling (nesting), torsie |
| `Project\` | eisen en sjablonen van KUBO / Octatube / Mammoet |
| `IO\` | projectbestand (.vwp) en STEP-export voor SolidWorks |

