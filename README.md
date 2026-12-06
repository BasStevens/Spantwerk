# Spantwerk 4.2

Ontwerp, analyseer en optimaliseer vakwerkspanten (2D en 3D) voor het SEM1-project (KUBO / Octatube / Mammoet).

- Spant tekenen of starten vanuit een projectsjabloon
- Staafkrachten, reacties en doorbuiging (stijfheidsmethode)
- Toets per staaf: vloei, knik, plooi, wringknik, aansluiting en bouten
- Optimizer: lichtste profiel per staaf in staal of aluminium, binnen de projectplaten
- Simulatielab, snijplan, stuklijst, rekenrapport en STEP-export

## Structuur

| Map | Inhoud |
|---|---|
| `src/VakwerkFBD.Core` | rekenmodel (zonder UI) |
| `src/Spantwerk` | WPF-applicatie |
| `docs/rekenmodel.md` | uitleg van het rekenmodel in gewone taal |

## Bouwen

Vereist de .NET 8 SDK (of nieuwer) op Windows.

```powershell
dotnet build Spantwerk.sln -c Release
dotnet publish src/Spantwerk -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o publish
```

## Herkomst van deze code

Deze broncode is met ILSpy teruggezet uit de gepubliceerde build van versie 4.2.0. Daardoor ontbreken de oorspronkelijke commentaarregels, en lokale variabelen hebben automatische namen (`num`, `num2`, ...).
