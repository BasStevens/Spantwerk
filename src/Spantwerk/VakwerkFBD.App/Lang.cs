using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;

namespace VakwerkFBD.App;

public static class Lang
{
	public static readonly string[] Names = new string[2] { "English", "Nederlands" };

	private static readonly (string, string)[] Zinsdelen = new (string, string)[86]
	{
		("Statically INdeterminate, degree", "Statisch ONbepaald, graad"),
		("Statically determinate", "Statisch bepaald"),
		("MECHANISM (under-determined)", "MECHANISME (onderbepaald)"),
		("unknown(s) short", "onbeke(n)de(n) tekort"),
		("Empty model", "Leeg model"),
		(" nodes  ·  ", " knopen  ·  "),
		(" members  ·  ", " staven  ·  "),
		("method of joints", "knopenmethode"),
		("stiffness method", "stijfheidsmethode"),
		("Solved with the", "Opgelost met de"),
		("mass ", "massa "),
		("failure load", "bezwijklast"),
		("efficiency", "efficiëntie"),
		("Optimized:", "Geoptimaliseerd:"),
		("Optimizing", "Optimaliseren"),
		("Iteration", "Iteratie"),
		("member(s) changed", "staaf/staven gewijzigd"),
		("Saved:", "Opgeslagen:"),
		("Opened:", "Geopend:"),
		("Undone", "Ongedaan gemaakt"),
		("Redone", "Opnieuw gedaan"),
		("Nothing to undo", "Niets om ongedaan te maken"),
		("Nothing to redo", "Niets om opnieuw te doen"),
		(" placed at ", " geplaatst op "),
		(" added", " toegevoegd"),
		(" deleted", " verwijderd"),
		(" moved to ", " verplaatst naar "),
		(" updated", " bijgewerkt"),
		("Symmetry on: axis at", "Symmetrie aan: as op"),
		("Everything you draw is mirrored.", "Alles wat je tekent wordt gespiegeld."),
		("Symmetry off", "Symmetrie uit"),
		("Auto members:", "Autostaven:"),
		("Minimal members:", "Minimale staven:"),
		("The truss is stable.", "Het vakwerk is stabiel."),
		("Not yet stable: add nodes, supports or members.", "Nog niet stabiel: voeg knopen, opleggingen of staven toe."),
		("Deflection at the load:", "Doorbuiging bij de last:"),
		("Safety factor", "Veiligheidsfactor"),
		("self-weight", "eigen gewicht"),
		("Draw a truss first", "Teken eerst een vakwerk"),
		("Project template", "Projectsjabloon"),
		("the requirements are shown in the drawing and on the right under Requirements", "de eisen staan in de tekening en rechts onder Eisen"),
		("Welcome. Choose a start option, or draw with Node and Member.", "Welkom. Kies een startoptie, of teken met Knoop en Staaf."),
		("Mirror node:", "Spiegelknoop:"),
		("supports", "opleggingen"),
		("top chord", "bovenrand"),
		("bottom chord", "onderrand"),
		("vertical", "verticaal"),
		("diagonal", "diagonaal"),
		("support leg", "poot"),
		("purlin", "gording"),
		("bracing", "windverband"),
		("yielding", "vloeien"),
		("flexural buckling", "knik"),
		("local buckling", "plooien"),
		("torsional-flexural buckling", "buig-wringknik"),
		("buckling + joint eccentricity", "knik + excentriciteit"),
		("slenderness limit", "slankheidsgrens"),
		("net section (bolt holes)", "netto doorsnede (boutgaten)"),
		("eccentric end connection", "excentrische aansluiting"),
		("bolt shear", "afschuiving bout"),
		("bearing", "stuik"),
		("(too slender)", "(te slank)"),
		("no profile", "geen profiel"),
		("Steel", "Staal"),
		("Box", "Koker"),
		("  ·  about ", "  ·  nog ongeveer "),
		(" left  ·  ", " over  ·  "),
		(" cores", " kernen"),
		("(steel ", "(staal "),
		(", joints ", ", verbindingen "),
		("fails at", "bezwijkt bij"),
		("sheets: steel", "platen: staal"),
		(", flat · ", ", vlak · "),
		(", gable · ", ", zadeldak · "),
		(", arch · ", ", boog · "),
		(", tapered · ", ", taps · "),
		("X-braced", "kruisverband"),
		("· span ", "· overspanning "),
		(", bottom ", ", onderrand "),
		(", depth ", ", hoogte "),
		(" panels", " velden"),
		(", 4 legs", ", 4 poten"),
		("· tower ", "· toren "),
		(", jib depth ", ", giekhoogte "),
		("· left ", "· links "),
		(", support ", ", oplegging ")
	};

	private static readonly DispatcherTimer Klok = new DispatcherTimer(DispatcherPriority.Background)
	{
		Interval = TimeSpan.FromMilliseconds(300.0)
	};

	private static readonly ConditionalWeakTable<object, string> Gezien = new ConditionalWeakTable<object, string>();

	private static readonly (Regex, string)[] Patronen = new (Regex, string)[55]
	{
		(new Regex("^Node (\\S+)$"), "Knoop $1"),
		(new Regex("^Member (\\S+)$"), "Staaf $1"),
		(new Regex("^Support (\\S+)$"), "Oplegging $1"),
		(new Regex("^Load on (\\S+)$"), "Belasting op $1"),
		(new Regex("^All (\\S+) members$"), "Alle $1-staven"),
		(new Regex("^(.*), from node (\\S+) to (\\S+)$"), "$1, van knoop $2 naar $3"),
		(new Regex("^(\\d+) nodes$"), "$1 knopen"),
		(new Regex("^members (.+) \\+ joints (.+)$"), "staven $1 + verbindingen $2"),
		(new Regex("^first: (.+)$"), "eerst: $1"),
		(new Regex("^limit (\\d+) mm, max (.+)$"), "grens $1 mm, max. $2"),
		(new Regex("^limit (\\d+) mm$"), "grens $1 mm"),
		(new Regex("^failure load / SF (.+)$"), "bezwijklast / VF $1"),
		(new Regex("^fails at (.+)$"), "bezwijkt bij $1"),
		(new Regex("^member (\\S+) \\(buckling!\\)$"), "staaf $1 (knik!)"),
		(new Regex("^member (\\S+)$"), "staaf $1"),
		(new Regex("^(\\d+) steel, (\\d+) alu members$"), "$1 staal-, $2 alu-staven"),
		(new Regex("^(\\d+) member\\(s\\) not OK$"), "$1 staaf/staven voldoen niet"),
		(new Regex("^Solved with the (.+) in (.+) ms\\.(.*)$"), "Opgelost met de $1 in $2 ms.$3"),
		(new Regex("^Solved with the (.+) in (.+) ms(.*)$"), "Opgelost met de $1 in $2 ms$3"),
		(new Regex("^Utilisation \\(forces × safety factor (.+)\\)$"), "Benutting (krachten × veiligheidsfactor $1)"),
		(new Regex("^Utilisation \\(× safety factor (.+)\\)$"), "Benutting (× veiligheidsfactor $1)"),
		(new Regex("^Green < 85 %, orange 85-100 %, red > 100 % \\(forces × SF (.+)\\)\\. Click a row to select the member\\.$"), "Groen < 85 %, oranje 85-100 %, rood > 100 % (krachten × VF $1). Klik een regel om de staaf te selecteren."),
		(new Regex("^Displacement: (.+)$"), "Verplaatsing: $1"),
		(new Regex("^Mirror node: (\\S+) \\(moves along when you drag\\)\\.$"), "Spiegelknoop: $1 (beweegt mee bij slepen)."),
		(new Regex("^✔  Meets the requirements of (.+)$"), "✔  Voldoet aan de eisen van $1"),
		(new Regex("^✖  Does not meet (\\d+) requirements? of (.+)$"), "✖  Voldoet niet aan $1 eis(en) van $2"),
		(new Regex("^Test load (.+) kg, max\\. deflection (.+) mm\\.(.*)$"), "Testlast $1 kg, max. doorbuiging $2 mm.$3"),
		(new Regex("^Project requirements (.+)$"), "Projecteisen $1"),
		(new Regex("^Cutting plan - (.+)$"), "Snijplan - $1"),
		(new Regex("^(.+) simulation$"), "$1-simulatie"),
		(new Regex("^Version (.+)$"), "Versie $1"),
		(new Regex("^Generating (\\S+) designs \\.\\.\\.$"), "$1-ontwerpen genereren ..."),
		(new Regex("^Generating (\\S+) designs in 3D \\.\\.\\.$"), "$1-ontwerpen genereren in 3D ..."),
		(new Regex("^Twisting moment M = (.+) N·m \\((.+) kg × (.+) mm\\)\\. The generator and the optimizer design for it; the shown design is re-checked live\\.$"), "Torsiemoment M = $1 N·m ($2 kg × $3 mm). De generator en de optimalisatie ontwerpen hiervoor; het getoonde ontwerp wordt direct opnieuw getoetst."),
		(new Regex("^(.+)  ·  torsion e = (.+) mm \\(M = (.+)\\)$"), "$1  ·  torsie e = $2 mm (M = $3)"),
		(new Regex("^(Done|Stopped): (\\d+) (\\S+) designs carry the load$"), "$1: $2 $3-ontwerpen dragen de last"),
		(new Regex("^(\\d+) / (\\d+) designs tested  ·  (\\d+) carry the load  ·  (\\S+) elapsed(.*)$"), "$1 / $2 ontwerpen getest  ·  $3 dragen de last  ·  $4 verstreken$5"),
		(new Regex("^(\\d+) layouts fit the build space; each is optimized for (\\d+) sheet thickness combination\\(s\\)\\.$"), "$1 opbouwen passen in de bouwruimte; elk wordt geoptimaliseerd voor $2 combinatie(s) van plaatdiktes."),
		(new Regex("^Lightest so far: (.+)$"), "Lichtste tot nu toe: $1"),
		(new Regex("^Lightest generated design: (.+)$"), "Lichtste gegenereerde ontwerp: $1"),
		(new Regex("^Testing design (\\d+): (.+)$"), "Ontwerp $1 wordt getest: $2"),
		(new Regex("^max\\. height (\\d+) mm$"), "max. hoogte $1 mm"),
		(new Regex("^keep clear (.+)$"), "vrij houden $1"),
		(new Regex("^symmetry  x = (.+)$"), "symmetrie  x = $1"),
		(new Regex("^(\\d+) points? of attention \\(orange\\)\\.$"), "$1 aandachtspunt(en) (oranje)."),
		(new Regex("^all nodes within (.+), height (.+)$"), "alle knopen binnen $1, hoogte $2"),
		(new Regex("^(\\d+) supports, all on a base plate$"), "$1 opleggingen, alle op een grondplaat"),
		(new Regex("^longer than the sheet \\(two parts needed\\): (.+)$"), "langer dan de plaat (twee delen nodig): $1"),
		(new Regex("^all members fit on a 1000 mm sheet$"), "alle staven passen uit een plaat van 1000 mm"),
		(new Regex("^(.+) \\(template with requirements\\)(.*)$"), "$1 (sjabloon met eisen)$2"),
		(new Regex("^Spantwerk  -  (.+)$"), "Spantwerk  -  $1"),
		(new Regex("^undeformed      deformed × (.+)$"), "onvervormd      vervormd × $1"),
		(new Regex("^How (.+) works$"), "Zo werkt $1"),
		(new Regex("^About (.+)$"), "Over $1"),
		(new Regex("^(.+): \\{0\\}$"), "$1")
	};

	private static readonly Dictionary<string, string> Nl;

	public static bool Dutch => AppSettings.Current.Language == "nl";

	public static string T(string s)
	{
		if (!Dutch || string.IsNullOrEmpty(s))
		{
			return s;
		}
		if (Nl.TryGetValue(s, out string value))
		{
			return value;
		}
		string text = s.Trim();
		if (text != s && Nl.TryGetValue(text, out string value2))
		{
			return s.Replace(text, value2);
		}
		(Regex, string)[] patronen = Patronen;
		for (int i = 0; i < patronen.Length; i++)
		{
			var (regex, replacement) = patronen[i];
			if (regex.IsMatch(s))
			{
				return Woorden(regex.Replace(s, replacement));
			}
		}
		return Woorden(s);
	}

	private static string Woorden(string s)
	{
		(string, string)[] zinsdelen = Zinsdelen;
		for (int i = 0; i < zinsdelen.Length; i++)
		{
			var (text, newValue) = zinsdelen[i];
			if (s.Contains(text))
			{
				s = s.Replace(text, newValue);
			}
		}
		return s;
	}

	public static void Install()
	{
		if (!Dutch)
		{
			return;
		}
		Klok.Tick += (object? _, EventArgs _) =>
		{
			if (Application.Current == null)
			{
				return;
			}
			foreach (Window window in Application.Current.Windows)
			{
				string text = T(window.Title);
				if (text != window.Title)
				{
					window.Title = text;
				}
				Loop(window);
			}
		};
		Klok.Start();
	}

	private static void Loop(DependencyObject d)
	{
		Vertaal(d);
		int childrenCount = VisualTreeHelper.GetChildrenCount(d);
		for (int i = 0; i < childrenCount; i++)
		{
			Loop(VisualTreeHelper.GetChild(d, i));
		}
	}

	private static bool Nieuw(object o, string tekst)
	{
		if (Gezien.TryGetValue(o, out string value) && value == tekst)
		{
			return false;
		}
		Gezien.AddOrUpdate(o, tekst);
		return true;
	}

	private static void Vertaal(DependencyObject o)
	{
		if (o is TextBlock textBlock && textBlock.Inlines.Count <= 1 && !BindingOperations.IsDataBound(textBlock, TextBlock.TextProperty) && textBlock.TemplatedParent == null && Nieuw(textBlock, textBlock.Text))
		{
			string text = T(textBlock.Text);
			if (text != textBlock.Text)
			{
				textBlock.Text = text;
				Gezien.AddOrUpdate(textBlock, text);
			}
		}
		if (o is FrameworkElement { ToolTip: string toolTip } frameworkElement)
		{
			string text2 = T(toolTip);
			if (text2 != toolTip)
			{
				frameworkElement.ToolTip = text2;
			}
		}
		if (o is HeaderedContentControl { Header: string header } headeredContentControl)
		{
			string text3 = T(header);
			if (text3 != header)
			{
				headeredContentControl.Header = text3;
			}
		}
		if (o is ContentControl contentControl && !(o is Window) && contentControl.Content is string text4)
		{
			string text5 = T(text4);
			if (text5 != text4)
			{
				contentControl.Content = text5;
			}
		}
		if (!(o is ListView { View: GridView view }))
		{
			return;
		}
		foreach (GridViewColumn column in view.Columns)
		{
			if (column.Header is string text6)
			{
				string text7 = T(text6);
				if (text7 != text6)
				{
					column.Header = text7;
				}
			}
		}
	}

	static Lang()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		dictionary["Design"] = "Ontwerp";
		dictionary["Analysis"] = "Berekenen";
		dictionary["Optimize"] = "Optimaliseren";
		dictionary["View"] = "Beeld";
		dictionary["Report"] = "Rapport";
		dictionary["Settings"] = "Instellingen";
		dictionary["FILE"] = "BESTAND";
		dictionary["DRAW"] = "TEKENEN";
		dictionary["DRAWING AIDS"] = "TEKENHULP";
		dictionary["EDIT"] = "BEWERKEN";
		dictionary["MODEL"] = "MODEL";
		dictionary["ANALYSIS"] = "BEREKENING";
		dictionary["LOADS & SAFETY"] = "LASTEN & VEILIGHEID";
		dictionary["DEFLECTION"] = "DOORBUIGING";
		dictionary["REQUIREMENTS"] = "EISEN";
		dictionary["PROFILES"] = "PROFIELEN";
		dictionary["DESIGN SEARCH"] = "ONTWERP ZOEKEN";
		dictionary["MANUFACTURING"] = "PRODUCTIE";
		dictionary["VIEW"] = "WEERGAVE";
		dictionary["COLOUR"] = "KLEUR";
		dictionary["SHOW"] = "TONEN";
		dictionary["BACKGROUND"] = "ACHTERGROND";
		dictionary["REPORT"] = "RAPPORT";
		dictionary["EXPORT"] = "EXPORT";
		dictionary["HELP"] = "HELP";
		dictionary["LANGUAGE"] = "TAAL";
		dictionary["START-UP"] = "OPSTARTEN";
		dictionary["DEFAULTS"] = "STANDAARDWAARDEN";
		dictionary["PROGRAM"] = "PROGRAMMA";
		dictionary["Start"] = "Start";
		dictionary["New"] = "Nieuw";
		dictionary["Open"] = "Openen";
		dictionary["Save"] = "Opslaan";
		dictionary["Select"] = "Selecteren";
		dictionary["Node"] = "Knoop";
		dictionary["Member"] = "Staaf";
		dictionary["Support"] = "Oplegging";
		dictionary["Load"] = "Belasting";
		dictionary["Delete"] = "Verwijderen";
		dictionary["Auto\nmembers"] = "Auto-\nstaven";
		dictionary["Symmetry"] = "Symmetrie";
		dictionary["Auto-\nconnect"] = "Auto-\nverbinden";
		dictionary["Minimal members"] = "Minimale staven";
		dictionary["Mirror model"] = "Model spiegelen";
		dictionary["Symmetry axis..."] = "Symmetrieas...";
		dictionary["Snap"] = "Vangen";
		dictionary["Undo"] = "Ongedaan";
		dictionary["Redo"] = "Opnieuw";
		dictionary["Tidy names"] = "Namen opschonen";
		dictionary["Add node..."] = "Knoop toevoegen...";
		dictionary["Add member..."] = "Staaf toevoegen...";
		dictionary["Title..."] = "Titel...";
		dictionary["Truss\ngenerator"] = "Vakwerk-\ngenerator";
		dictionary["2D to 3D"] = "2D naar 3D";
		dictionary["Solve"] = "Oplossen";
		dictionary["Model\ncheck"] = "Model-\ncontrole";
		dictionary["Test load"] = "Testlast";
		dictionary["Show\ndeflection"] = "Doorbuiging\ntonen";
		dictionary["Animate"] = "Animeren";
		dictionary["Scale"] = "Schaal";
		dictionary["Check\nrequirements"] = "Eisen\ntoetsen";
		dictionary["Edit\ndimensions"] = "Maten\naanpassen";
		dictionary["Optimize\n(lightest)"] = "Optimaliseren\n(lichtst)";
		dictionary["Same profile for all..."] = "Zelfde profiel voor alle...";
		dictionary["Standard sections..."] = "Standaardprofielen...";
		dictionary["Clear profiles"] = "Profielen wissen";
		dictionary["Simulation\nlab"] = "Simulatie-\nlab";
		dictionary["Cutting\nplan"] = "Snij-\nplan";
		dictionary["Sheets..."] = "Platen...";
		dictionary["3D view"] = "3D-weergave";
		dictionary["Fit all"] = "Alles in beeld";
		dictionary["Colour members by"] = "Staven kleuren naar";
		dictionary["Labels"] = "Labels";
		dictionary["Member\nnames"] = "Staaf-\nnamen";
		dictionary["Forces"] = "Krachten";
		dictionary["Require-\nments"] = "Eisen";
		dictionary["Profiles"] = "Profielen";
		dictionary["Test rig\nin 3D"] = "Proefopstelling\nin 3D";
		dictionary["Environment"] = "Omgeving";
		dictionary["Image..."] = "Afbeelding...";
		dictionary["Calculation\nreport"] = "Reken-\nverslag";
		dictionary["Bill of\nmaterials"] = "Stuk-\nlijst";
		dictionary["Cutting\nlist"] = "Snij-\nlijst";
		dictionary["Solid-\nWorks"] = "Solid-\nWorks";
		dictionary["How it\nworks"] = "Zo werkt\nhet";
		dictionary["Shortcuts"] = "Sneltoetsen";
		dictionary["About"] = "Over";
		dictionary["Language"] = "Taal";
		dictionary["Start screen"] = "Startscherm";
		dictionary["Simulation lab"] = "Simulatielab";
		dictionary["How it works"] = "Zo werkt het";
		dictionary["Show start screen"] = "Startscherm\ntonen";
		dictionary["Show guide"] = "Uitleg\ntonen";
		dictionary["Loads &\nsafety..."] = "Lasten &\nveiligheid...";
		dictionary["Sheets\n..."] = "Platen\n...";
		dictionary["Reset\nsettings"] = "Instellingen\nherstellen";
		dictionary["Settings\nfolder"] = "Instellingen-\nmap";
		dictionary["Start screen: new, templates, simulations, recent files"] = "Startscherm: nieuw, sjablonen, simulaties, recente bestanden";
		dictionary["New 2D truss (Ctrl+N)"] = "Nieuw 2D-vakwerk (Ctrl+N)";
		dictionary["Open a project (.vwp) (Ctrl+O)"] = "Project openen (.vwp) (Ctrl+O)";
		dictionary["Save (Ctrl+S)"] = "Opslaan (Ctrl+S)";
		dictionary["Click a node or member to see or change it; drag a node to move it (Esc)"] = "Klik een knoop of staaf om hem te bekijken of te wijzigen; sleep een knoop om hem te verplaatsen (Esc)";
		dictionary["Click in the grid to place a node (snaps to grid, nodes and alignment guides)"] = "Klik in het raster om een knoop te plaatsen (vangt op raster, knopen en hulplijnen)";
		dictionary["Click node after node to connect them; Shift = 15° steps; Esc stops"] = "Klik knoop na knoop om ze te verbinden; Shift = stappen van 15°; Esc stopt";
		dictionary["Click a node to choose its support (pinned, roller)"] = "Klik een knoop om de oplegging te kiezen (scharnier, rol)";
		dictionary["Click a node to enter the load (kN or kg)"] = "Klik een knoop om de last in te vullen (kN of kg)";
		dictionary["Click a node or member to delete it"] = "Klik een knoop of staaf om hem te verwijderen";
		dictionary["Connect all nodes automatically (triangulation, skips the keep-clear space)  (A)"] = "Verbind alle knopen automatisch (driehoeken, slaat de vrije ruimte over)  (A)";
		dictionary["Mirror axis (dashed line): every node and member you draw is mirrored; dragging moves both (M)"] = "Spiegelas (stippellijn): elke knoop en staaf die je tekent wordt gespiegeld; slepen verplaatst beide (M)";
		dictionary["New nodes are connected to the nearest nodes automatically"] = "Nieuwe knopen worden automatisch met de dichtstbijzijnde knopen verbonden";
		dictionary["Member forces, reactions, utilisation, failure load and deflection (F5)"] = "Staafkrachten, reacties, benutting, bezwijklast en doorbuiging (F5)";
		dictionary["For every member the lightest profile: steel and aluminium, strip / L / U / box / 2L / 2U (F6)"] = "Per staaf het lichtste profiel: staal en aluminium, strip / L / U / koker / 2L / 2U (F6)";
		dictionary["Utilisation = heat map of how hard each member works"] = "Benutting = kleurenkaart van hoe zwaar elke staaf belast wordt";
		dictionary["Scene behind the truss"] = "Omgeving achter het vakwerk";
		dictionary["Results"] = "Resultaten";
		dictionary["Members & profiles"] = "Staven & profielen";
		dictionary["Requirements"] = "Eisen";
		dictionary["Info"] = "Info";
		dictionary["Properties"] = "Eigenschappen";
		dictionary["Support reactions"] = "Oplegreacties";
		dictionary["Nodes  (double-click to edit)"] = "Knopen  (dubbelklik = wijzigen)";
		dictionary["Click a node or a member in the drawing to see and change its data here."] = "Klik een knoop of staaf in de tekening om hier de gegevens te zien en te wijzigen.";
		dictionary["MODEL"] = "MODEL";
		dictionary["MEMBER NAMES"] = "STAAFNAMEN";
		dictionary["ASSIGN PROFILE"] = "PROFIEL TOEWIJZEN";
		dictionary["Title"] = "Titel";
		dictionary["Type"] = "Soort";
		dictionary["Nodes"] = "Knopen";
		dictionary["Members"] = "Staven";
		dictionary["Stability"] = "Stabiliteit";
		dictionary["Safety factor"] = "Veiligheidsfactor";
		dictionary["Loads & safety..."] = "Lasten & veiligheid...";
		dictionary["Tidy node names"] = "Knoopnamen opschonen";
		dictionary["Name"] = "Naam";
		dictionary["Length"] = "Lengte";
		dictionary["Force"] = "Kracht";
		dictionary["Profile"] = "Profiel";
		dictionary["Section"] = "Doorsnede";
		dictionary["Mass"] = "Massa";
		dictionary["Flat strip"] = "Vlakke strook";
		dictionary["Utilisation"] = "Benutting";
		dictionary["Capacity"] = "Capaciteit";
		dictionary["Bolts"] = "Bouten";
		dictionary["Fails at"] = "Bezwijkt bij";
		dictionary["Shape"] = "Vorm";
		dictionary["Metal"] = "Metaal";
		dictionary["h / width [mm]"] = "h / breedte [mm]";
		dictionary["flange b [mm]"] = "flens b [mm]";
		dictionary["This member"] = "Deze staaf";
		dictionary["Delete member"] = "Staaf verwijderen";
		dictionary["Apply"] = "Toepassen";
		dictionary["tension"] = "trek";
		dictionary["compression"] = "druk";
		dictionary["compression (buckling!)"] = "druk (knik!)";
		dictionary["zero-force member"] = "nulstaaf";
		dictionary["zero"] = "nul";
		dictionary["not solved yet (F5)"] = "nog niet berekend (F5)";
		dictionary["2D truss"] = "2D-vakwerk";
		dictionary["3D truss"] = "3D-vakwerk";
		dictionary["TC = top chord, BC = bottom chord, V = vertical, D = diagonal, LG = support leg; in 3D also C = chord, P = purlin, X = bracing. Numbered from left to right."] = "TC = bovenrand, BC = onderrand, V = verticaal, D = diagonaal, LG = poot naar de oplegging; in 3D ook C = rand, P = gording, X = windverband. Genummerd van links naar rechts.";
		dictionary["Structure mass"] = "Massa constructie";
		dictionary["Predicted failure load"] = "Voorspelde bezwijklast";
		dictionary["Efficiency"] = "Efficiëntie";
		dictionary["carried load / own weight"] = "gedragen last / eigen gewicht";
		dictionary["Highest utilisation"] = "Hoogste benutting";
		dictionary["Deflection at load"] = "Doorbuiging bij de last";
		dictionary["Working load"] = "Toelaatbare last";
		dictionary["Largest tension"] = "Grootste trek";
		dictionary["Largest compression"] = "Grootste druk";
		dictionary["Max. displacement"] = "Max. verplaatsing";
		dictionary["all members OK"] = "alle staven voldoen";
		dictionary["Check again"] = "Opnieuw toetsen";
		dictionary["Edit dimensions..."] = "Maten aanpassen...";
		dictionary["Optimize (F6)"] = "Optimaliseren (F6)";
		dictionary["Cutting plan"] = "Snijplan";
		dictionary["Node"] = "Knoop";
		dictionary["x [mm]"] = "x [mm]";
		dictionary["Support / load"] = "Oplegging / last";
		dictionary["L [mm]"] = "L [mm]";
		dictionary["Reaction"] = "Reactie";
		dictionary["Value [kN]"] = "Waarde [kN]";
		dictionary["Requirement"] = "Eis";
		dictionary["Details"] = "Toelichting";
		dictionary["Util."] = "Benut.";
		dictionary["Governing"] = "Maatgevend";
		dictionary["Mass [g]"] = "Massa [g]";
		dictionary["No model yet. Choose a template on the start screen or draw one yourself."] = "Nog geen model. Kies een sjabloon op het startscherm of teken zelf.";
		dictionary["Not solved yet. Press Solve (F5) to see member forces, reactions and deflection."] = "Nog niet berekend. Klik Oplossen (F5) voor staafkrachten, reacties en doorbuiging.";
		dictionary["Ready"] = "Klaar";
		dictionary["New 2D truss"] = "Nieuw 2D-vakwerk";
		dictionary["New 3D truss"] = "Nieuw 3D-vakwerk";
		dictionary["Open project..."] = "Project openen...";
		dictionary["Welcome"] = "Welkom";
		dictionary["Design, calculate and optimize the lightest truss for your project."] = "Ontwerp, bereken en optimaliseer het lichtste vakwerk voor je project.";
		dictionary["Go to the editor  →"] = "Naar de editor  →";
		dictionary["Create"] = "Maken";
		dictionary["Build your own truss"] = "Zelf een vakwerk bouwen";
		dictionary["Empty 2D drawing: place nodes, connect members, use symmetry and auto members."] = "Lege 2D-tekening: knopen plaatsen, staven verbinden, symmetrie en autostaven gebruiken.";
		dictionary["Empty 3D model; or draw in 2D and use '2D to 3D'."] = "Leeg 3D-model; of teken in 2D en gebruik '2D naar 3D'.";
		dictionary["Truss generator"] = "Vakwerkgenerator";
		dictionary["Warren, Pratt, Howe, K-truss, Fink or arch with your own span and height."] = "Warren, Pratt, Howe, K-vakwerk, Fink of boog met eigen overspanning en hoogte.";
		dictionary["Open a project"] = "Project openen";
		dictionary["A .vwp file from Spantwerk or VakwerkFBD."] = "Een .vwp-bestand van Spantwerk of VakwerkFBD.";
		dictionary["Build from a project template  (SEM1, with the requirements of the project booklet)"] = "Bouwen vanuit een projectsjabloon  (SEM1, met de eisen uit het projectboekje)";
		dictionary["Greenhouse roof truss over a 900 × 700 mm free space, heating element of 70 kg in the middle."] = "Kasdakspant over een vrije ruimte van 900 × 700 mm, verwarmingselement van 70 kg in het midden.";
		dictionary["Roof with a cantilever; 70 kg hangs from a carabiner at the tip."] = "Dak met overstek; 70 kg hangt aan een karabijnhaak aan het eind.";
		dictionary["Quay crane that lifts 70 kg over the water; the base plate is the only support."] = "Kadekraan die 70 kg boven het water tilt; de basisplaat is de enige oplegging.";
		dictionary["Open template"] = "Sjabloon openen  →";
		dictionary["Open template  →"] = "Sjabloon openen  →";
		dictionary["Open in the lab  →"] = "Openen in het lab  →";
		dictionary["Simulations  (test profiles, search the lightest layout)"] = "Simulaties  (profielen testen, lichtste opbouw zoeken)";
		dictionary["Load the project truss with strip, L, U, box, 2L or 2U profiles in steel or aluminium, compare mass, failure load and efficiency, or let the lab search all layouts."] = "Belast het projectvakwerk met strip-, L-, U-, koker-, 2L- of 2U-profielen in staal of aluminium, vergelijk massa, bezwijklast en efficiëntie, of laat het lab alle opbouwen doorzoeken.";
		dictionary["Truss types"] = "Vakwerksoorten";
		dictionary["Recent"] = "Recent";
		dictionary["Tips"] = "Tips";
		dictionary["Show this screen at start-up"] = "Dit scherm tonen bij het opstarten";
		dictionary["No recent projects yet. Saved projects appear here."] = "Nog geen recente projecten. Opgeslagen projecten verschijnen hier.";
		dictionary["•  Press M to switch the symmetry line on: everything you draw is mirrored."] = "•  Druk op M voor de symmetrielijn: alles wat je tekent wordt gespiegeld.";
		dictionary["•  Place a few nodes and press A (Auto members) to connect them."] = "•  Plaats een paar knopen en druk op A (Autostaven) om ze te verbinden.";
		dictionary["•  Colour by Utilisation shows where the weak spots are."] = "•  Kleuren naar Benutting laat zien waar de zwakke plekken zitten.";
		dictionary["•  Optimize (F6) compares steel and aluminium for every member."] = "•  Optimaliseren (F6) vergelijkt staal en aluminium per staaf.";
		dictionary["•  Analysis > Show deflection animates how far the truss bends."] = "•  Berekenen > Doorbuiging tonen laat zien hoe ver het vakwerk doorbuigt.";
		dictionary["From an idea to the lightest truss that carries the test load, in five steps."] = "Van idee naar het lichtste vakwerk dat de testlast draagt, in vijf stappen.";
		dictionary["Supports and load"] = "Opleggingen en last";
		dictionary["Solve (F5)"] = "Oplossen (F5)";
		dictionary["Check and build"] = "Controleren en bouwen";
		dictionary["Got it"] = "Begrepen";
		dictionary["Don't show this again at start-up"] = "Niet meer tonen bij het opstarten";
		dictionary["Pick a project template (KUBO, Octatube, Mammoet) or a truss generator on the start screen, or draw yourself: Node, then Member. Symmetry (M) mirrors everything you draw; Auto members (A) connects your nodes."] = "Kies een projectsjabloon (KUBO, Octatube, Mammoet) of een vakwerkgenerator op het startscherm, of teken zelf: Knoop, dan Staaf. Symmetrie (M) spiegelt alles wat je tekent; Autostaven (A) verbindt je knopen.";
		dictionary["Choose Support or Load and click a node. Analysis > Test load puts the 70 kg on the load point."] = "Kies Oplegging of Belasting en klik een knoop. Berekenen > Testlast zet de 70 kg op het lastpunt.";
		dictionary["Member forces, reactions and deflection. Colour by Utilisation shows a heat map from green (easy) to red (critical), with a legend."] = "Staafkrachten, reacties en doorbuiging. Kleuren naar Benutting geeft een kleurenkaart van groen (licht) tot rood (kritiek), met legenda.";
		dictionary["Every member gets the lightest profile in steel or aluminium: flat strip, L, U, box, 2L or 2U, with safety factor, buckling, bolts and the available sheets taken into account. Click a member to change its profile yourself."] = "Elke staaf krijgt het lichtste profiel in staal of aluminium: strip, L, U, koker, 2L of 2U, rekening houdend met veiligheidsfactor, knik, bouten en de beschikbare platen. Klik een staaf om zelf het profiel te wijzigen.";
		dictionary["Requirements shows what the project demands. Cutting plan nests the strips on the sheets; Report makes the calculation report, bill of materials, cutting list and a SolidWorks export."] = "Eisen toont wat het project vraagt. Snijplan legt de stroken op de platen; Rapport maakt het rekenverslag, de stuklijst, de snijlijst en een SolidWorks-export.";
		dictionary["Mouse: wheel = zoom, right-drag = pan; in 3D left-drag = rotate.  Shortcuts: Report > Shortcuts."] = "Muis: wieltje = zoomen, rechts slepen = schuiven; in 3D links slepen = draaien.  Sneltoetsen: Rapport > Sneltoetsen.";
		dictionary["OK"] = "OK";
		dictionary["Cancel"] = "Annuleren";
		dictionary["Loads & safety"] = "Lasten & veiligheid";
		dictionary["Available sheets"] = "Beschikbare platen";
		dictionary["Optimize: lightest profile per member"] = "Optimaliseren: lichtste profiel per staaf";
		dictionary["Same profile for all members"] = "Zelfde profiel voor alle staven";
		dictionary["Standard sections"] = "Standaardprofielen";
		dictionary["Symmetry axis"] = "Symmetrieas";
		dictionary["Add node"] = "Knoop toevoegen";
		dictionary["Add member"] = "Staaf toevoegen";
		dictionary["From node"] = "Van knoop";
		dictionary["To node"] = "Naar knoop";
		dictionary["Truss type"] = "Vakwerksoort";
		dictionary["Span [mm]"] = "Overspanning [mm]";
		dictionary["Height [mm]"] = "Hoogte [mm]";
		dictionary["Number of panels"] = "Aantal velden";
		dictionary["Mass [kg]"] = "Massa [kg]";
		dictionary["Remove other loads"] = "Andere lasten verwijderen";
		dictionary["Steel (DC01 sheet)"] = "Staal (DC01-plaat)";
		dictionary["Aluminium (1050A sheet)"] = "Aluminium (1050A-plaat)";
		dictionary["Sheet thickness [mm]"] = "Plaatdikte [mm]";
		dictionary["Smallest profile size [mm]"] = "Kleinste profielmaat [mm]";
		dictionary["Largest profile size [mm]"] = "Grootste profielmaat [mm]";
		dictionary["Size step [mm]"] = "Maatstap [mm]";
		dictionary["Maximum utilisation (1.0 = 100 %)"] = "Maximale benutting (1,0 = 100 %)";
		dictionary["Stay within the available sheets"] = "Binnen de beschikbare platen blijven";
		dictionary["Safety factor (forces × SF must be below the capacity)"] = "Veiligheidsfactor (krachten × VF moeten onder de capaciteit blijven)";
		dictionary["Dynamic load factor (1.0 = static)"] = "Dynamische factor (1,0 = statisch)";
		dictionary["Include self-weight (members and joints)"] = "Eigen gewicht meenemen (staven en verbindingen)";
		dictionary["Buckling length factor β (1.0 = pinned ends)"] = "Kniklengtefactor β (1,0 = scharnierend)";
		dictionary["Deflection limit at the load [mm]"] = "Doorbuigingsgrens bij de last [mm]";
		dictionary["Check bolts (shear and bearing)"] = "Bouten toetsen (afschuiving en stuik)";
		dictionary["Bolt size"] = "Boutmaat";
		dictionary["Bolts per member end"] = "Bouten per staafeinde";
		dictionary["End distance e1 [mm]"] = "Eindafstand e1 [mm]";
		dictionary["Count bolts and gusset plates in the mass"] = "Bouten en knoopplaten meetellen in de massa";
		dictionary["Gusset area per member end [mm²]"] = "Knoopplaat per staafeinde [mm²]";
		dictionary["Box (closed, folded)"] = "Koker (gesloten, gezet)";
		dictionary["U-profile (channel)"] = "U-profiel";
		dictionary["L-profile (angle)"] = "L-profiel (hoek)";
		dictionary["2L (two angles back to back)"] = "2L (twee hoeken rug aan rug)";
		dictionary["2U (two channels back to back)"] = "2U (twee U's rug aan rug)";
		dictionary["Set-up"] = "OPSTELLING";
		dictionary["SET-UP"] = "OPSTELLING";
		dictionary["TEST ONE PROFILE FOR ALL MEMBERS"] = "EEN PROFIEL VOOR ALLE STAVEN TESTEN";
		dictionary["OPTIMIZE"] = "OPTIMALISEREN";
		dictionary["USE THE RESULT"] = "RESULTAAT GEBRUIKEN";
		dictionary["Truss"] = "Vakwerk";
		dictionary["Test load [kg]"] = "Testlast [kg]";
		dictionary["Run test"] = "Test uitvoeren";
		dictionary["Compare all profiles"] = "Alle profielen vergelijken";
		dictionary["Optimize per member"] = "Per staaf optimaliseren";
		dictionary["Search all layouts"] = "Alle opbouwen doorzoeken";
		dictionary["Stop search"] = "Zoeken stoppen";
		dictionary["Colour by"] = "Kleuren naar";
		dictionary["Show deflection"] = "Doorbuiging tonen";
		dictionary["Open in the editor"] = "Openen in de editor";
		dictionary["Comparison  (click a row to show it)"] = "Vergelijking  (klik een regel om hem te tonen)";
		dictionary["Verdict"] = "Oordeel";
		dictionary["Design"] = "Ontwerp";
		dictionary["Test a project truss with different profiles and metals, or let the lab search all layouts for the lightest design."] = "Test een projectvakwerk met verschillende profielen en metalen, of laat het lab alle opbouwen doorzoeken naar het lichtste ontwerp.";
		dictionary["Piece"] = "Stuk";
		dictionary["Strip width"] = "Strookbreedte";
		dictionary["Folding"] = "Zetten";
		dictionary["Save cutting list (CSV)"] = "Snijlijst opslaan (CSV)";
		dictionary["✔  All strips fit on the available sheets"] = "✔  Alle stroken passen op de beschikbare platen";
		dictionary["✖  The strips do NOT fit on the available sheets"] = "✖  De stroken passen NIET op de beschikbare platen";
		dictionary["Deflection"] = "Doorbuiging";
		dictionary["Steel (DC01)"] = "Staal (DC01)";
		dictionary["Aluminium (1050A)"] = "Aluminium (1050A)";
		dictionary["Start here"] = "Begin hier";
		dictionary["Material"] = "Materiaal";
		dictionary["Steel"] = "Staal";
		dictionary["Aluminium"] = "Aluminium";
		dictionary["No profile"] = "Geen profiel";
		dictionary["Axial force  (blue = compression, red = tension)"] = "Normaalkracht  (blauw = druk, rood = trek)";
		dictionary["Axial force: blue = compression, red = tension"] = "Normaalkracht: blauw = druk, rood = trek";
		dictionary["Relative load  |N| / |N|max  (no profiles yet)"] = "Relatieve belasting  |N| / |N|max  (nog geen profielen)";
		dictionary["Relative load |N| / |N|max"] = "Relatieve belasting |N| / |N|max";
		dictionary["Pick a template on the Home screen (KUBO, Octatube, Mammoet, or a truss generator),\nor click  Node  and click in the grid, then  Member  to connect nodes.\nTip: place a few nodes and press  Auto members  to connect them for you."] = "Kies een sjabloon op het startscherm (KUBO, Octatube, Mammoet of een vakwerkgenerator),\nof klik op  Knoop  en klik in het raster, daarna  Staaf  om knopen te verbinden.\nTip: plaats een paar knopen en druk op  Autostaven  om ze te laten verbinden.";
		dictionary["Node: click in the grid  ·  snaps to grid, nodes and dashed alignment guides"] = "Knoop: klik in het raster  ·  vangt op raster, knopen en hulplijnen";
		dictionary["Member: click node after node (empty spot = new node)  ·  Shift = 15° steps  ·  Esc = stop"] = "Staaf: klik knoop na knoop (lege plek = nieuwe knoop)  ·  Shift = 15°-stappen  ·  Esc = stoppen";
		dictionary["Support: click a node"] = "Oplegging: klik een knoop";
		dictionary["Load: click a node"] = "Belasting: klik een knoop";
		dictionary["Delete: click a node or member"] = "Verwijderen: klik een knoop of staaf";
		dictionary["Select: click a node or member  ·  drag to move  ·  wheel = zoom, right-drag = pan"] = "Selecteren: klik een knoop of staaf  ·  slepen = verplaatsen  ·  wieltje = zoomen, rechts slepen = schuiven";
		dictionary["Interface language"] = "Taal van het programma";
		dictionary["Restart now?"] = "Nu opnieuw starten?";
		dictionary["Reset all settings to their defaults? The program restarts."] = "Alle instellingen terugzetten naar de standaard? Het programma start opnieuw.";
		dictionary["Unexpected error"] = "Onverwachte fout";
		dictionary["Bolts &\ngussets"] = "Bouten &\nknoopplaten";
		dictionary["Bolts & gusset plates in 3D"] = "Bouten & knoopplaten in 3D";
		dictionary["3D: gusset plates, bolts, washers and nuts at every joint (bolt size and number from Loads & safety)"] = "3D: knoopplaten, bouten, ringen en moeren bij elke verbinding (boutmaat en aantal uit Lasten & veiligheid)";
		dictionary["Torsion (load off-centre)"] = "Torsie (last uit het midden)";
		dictionary["Centred load: no twist (the static test case)."] = "Last in het midden: geen torsie (de statische testsituatie).";
		dictionary["Works on 3D designs (two truss planes): generate in 3D or open a 3D design. The generator then optimizes every design for this twist."] = "Werkt op 3D-ontwerpen (twee vakwerkvlakken): genereer in 3D of open een 3D-ontwerp. De generator optimaliseert dan elk ontwerp voor deze torsie.";
		dictionary["Shifts the test load sideways between the two truss planes. The structure is twisted by M = F × e; the bracing between the planes has to carry it. 0 = centred static load."] = "Verschuift de testlast zijwaarts tussen de twee vakwerkvlakken. De constructie wordt getordeerd met M = F × e; het verband tussen de vlakken moet dat opnemen. 0 = statische last in het midden.";
		dictionary["3D (two planes + bracing)"] = "3D (twee vlakken + verband)";
		dictionary["2D (one truss plane)"] = "2D (één vakwerkvlak)";
		dictionary["GENERATE DESIGNS"] = "ONTWERPEN GENEREREN";
		dictionary["Generate designs"] = "Ontwerpen genereren";
		dictionary["Search depth"] = "Zoekdiepte";
		dictionary["Metals"] = "Metalen";
		dictionary["Quick"] = "Snel";
		dictionary["Normal"] = "Normaal";
		dictionary["Thorough"] = "Grondig";
		dictionary["Stop"] = "Stoppen";
		dictionary["Steel + aluminium"] = "Staal + aluminium";
		dictionary["Steel only"] = "Alleen staal";
		dictionary["Aluminium only"] = "Alleen aluminium";
		dictionary["Show each design while it is tested"] = "Elk ontwerp tonen terwijl het getest wordt";
		dictionary["Builds many different trusses for the project (Pratt, Howe, Warren, X-braced; flat, gable, arch; spans, heights, panels), gives each the lightest profiles and ranks the ones that carry the load by their own mass."] = "Maakt veel verschillende vakwerken voor het project (Pratt, Howe, Warren, kruisverband; vlak, zadeldak, boog; overspanningen, hoogtes, velden), geeft elk de lichtste profielen en rangschikt de ontwerpen die de last dragen op eigen massa.";
		dictionary["dots = designs that carry the load (own mass), line = lightest so far"] = "stippen = ontwerpen die de last dragen (eigen massa), lijn = lichtste tot nu toe";
		dictionary["No design carries the load yet ..."] = "Nog geen ontwerp draagt de last ...";
		dictionary["Building the layouts ..."] = "Opbouwen maken ...";
		dictionary["Choose KUBO, Octatube or Mammoet to generate designs."] = "Kies KUBO, Octatube of Mammoet om ontwerpen te genereren.";
		dictionary["The design generator works for the KUBO, Octatube and Mammoet projects."] = "De ontwerpgenerator werkt voor de projecten KUBO, Octatube en Mammoet.";
		dictionary["Generate, optimize and rank many trusses on all processor cores"] = "Veel vakwerken genereren, optimaliseren en rangschikken op alle processorkernen";
		dictionary["Stop generating (the designs found so far are kept)"] = "Stoppen met genereren (de gevonden ontwerpen blijven bewaard)";
		dictionary["Language changed"] = "Taal gewijzigd";
		dictionary["Language / Taal"] = "Taal / Language";
		dictionary["The model has unsaved changes. Save first?"] = "Het model heeft niet-opgeslagen wijzigingen. Eerst opslaan?";
		dictionary["Opening failed"] = "Openen mislukt";
		dictionary["Saving failed"] = "Opslaan mislukt";
		dictionary["Export for SolidWorks"] = "Opslaan voor SolidWorks";
		dictionary["Export for SolidWorks failed"] = "Opslaan voor SolidWorks mislukt";
		dictionary["Enter numbers."] = "Vul getallen in.";
		dictionary["Enter valid numbers."] = "Vul geldige getallen in.";
		dictionary["Enter a number everywhere."] = "Vul overal een getal in.";
		dictionary["Enter numbers everywhere (point or comma) and a unique name."] = "Vul overal getallen in (punt of komma) en een unieke naam.";
		dictionary["Enter valid sizes: h and b larger than 2 × t."] = "Vul geldige maten in: h en b groter dan 2 × t.";
		dictionary["Enter valid sizes: h larger than 2 × t."] = "Vul geldige maten in: h groter dan 2 × t.";
		dictionary["Enter a new (unique) name and numbers."] = "Vul een nieuwe (unieke) naam en getallen in.";
		dictionary["Enter valid numbers (panels at least 1)."] = "Vul geldige getallen in (minstens 1 veld).";
		dictionary["Allow at least one metal and one shape."] = "Sta minstens een metaal en een vorm toe.";
		dictionary["Put a load on the truss first (Load, or Analysis > Test load)."] = "Zet eerst een last op het vakwerk (Belasting, of Berekenen > Testlast).";
		dictionary["Optimize: result"] = "Optimaliseren: resultaat";
		dictionary["Model check"] = "Modelcontrole";
		dictionary["No warnings."] = "Geen waarschuwingen.";
		dictionary["Keyboard shortcuts"] = "Sneltoetsen";
		dictionary["Tip: use Auto members to add the missing members."] = "Tip: gebruik Autostaven om de ontbrekende staven toe te voegen.";
		dictionary["Tip: use Auto members to make the truss stable."] = "Tip: gebruik Autostaven om het vakwerk stabiel te maken.";
		dictionary["There are no sheet profiles yet. Press Optimize (F6) or assign profiles first."] = "Er zijn nog geen plaatprofielen. Klik eerst Optimaliseren (F6) of kies profielen.";
		dictionary["This image could not be read."] = "Deze afbeelding kon niet gelezen worden.";
		dictionary["Background"] = "Achtergrond";
		dictionary["The truss needs at least two supports."] = "Het vakwerk heeft minstens twee opleggingen nodig.";
		dictionary["Draw or open a 2D truss first. This function turns it into a 3D model."] = "Teken of open eerst een 2D-vakwerk. Deze functie maakt er een 3D-model van.";
		dictionary["Solve"] = "Oplossen";
		dictionary["Cutting list"] = "Snijlijst";
		dictionary["Sheets"] = "Platen";
		dictionary["Optimize"] = "Optimaliseren";
		dictionary["System cannot be solved: rank"] = "Stelsel niet oplosbaar: rang";
		dictionary["Check the supports and whether all nodes are sufficiently connected (triangulated)."] = "Controleer de opleggingen en of alle knopen voldoende verbonden (verdriehoekt) zijn.";
		dictionary["The structure is not stable in all directions (too few members or supports, or a node without a member)."] = "De constructie is niet in alle richtingen stabiel (te weinig staven of opleggingen, of een knoop zonder staaf).";
		dictionary["Mechanism: the stiffness matrix is singular."] = "Mechanisme: de stijfheidsmatrix is singulier.";
		dictionary["The structure is not stable (too few members or supports, or a node without a member)."] = "De constructie is niet stabiel (te weinig staven of opleggingen, of een knoop zonder staaf).";
		dictionary["pinned"] = "scharnier";
		dictionary["roller (slides horizontally)"] = "rol (schuift horizontaal)";
		dictionary["roller (slides vertically)"] = "rol (schuift verticaal)";
		dictionary["pinned (x, y, z fixed)"] = "scharnier (x, y, z vast)";
		dictionary["roller (z fixed only)"] = "rol (alleen z vast)";
		dictionary["roller along x"] = "rol langs x";
		dictionary["roller along y"] = "rol langs y";
		dictionary["roller along z"] = "rol langs z";
		dictionary["(none)"] = "(geen)";
		dictionary["Round tube"] = "Ronde buis";
		dictionary["member"] = "staaf";
		dictionary["-"] = "-";
		dictionary["Build space"] = "Bouwruimte";
		dictionary["Free space"] = "Vrije ruimte";
		dictionary["Supports on the base plates"] = "Opleggingen op de grondplaten";
		dictionary["Load at the load point"] = "Last op het lastpunt";
		dictionary["Strip length"] = "Strooklengte";
		dictionary["Carries the test load"] = "Draagt de testlast";
		dictionary["Model"] = "Model";
		dictionary["no member passes through the free space"] = "geen staaf door de vrij te houden ruimte";
		dictionary["Design, analyse and optimize trusses"] = "Vakwerken ontwerpen, berekenen en optimaliseren";
		dictionary["New 2D truss"] = "Nieuw 2D-vakwerk";
		dictionary["New 3D truss"] = "Nieuw 3D-vakwerk";
		dictionary["Load capacity and deflection are checked once every member has a profile (Optimize, F6)."] = "Draagkracht en doorbuiging worden getoetst zodra elke staaf een profiel heeft (Optimaliseren, F6).";
		dictionary["This model has no project requirements. Choose KUBO, Octatube or Mammoet on the start screen, or click 'Check again' to pick a project."] = "Dit model heeft geen projecteisen. Kies KUBO, Octatube of Mammoet op het startscherm, of klik 'Opnieuw toetsen' om een project te kiezen.";
		dictionary["No profiles yet. Press Optimize (F6): every member gets the lightest profile (steel or aluminium; strip, L, U, box, 2L or 2U) that carries its force with the safety factor. Or click a member and assign a profile yourself."] = "Nog geen profielen. Klik Optimaliseren (F6): elke staaf krijgt het lichtste profiel (staal of aluminium; strip, L, U, koker, 2L of 2U) dat zijn kracht met de veiligheidsfactor draagt. Of klik een staaf en kies zelf een profiel.";
		dictionary["Profiles chosen; solve the model (F5) to see the utilisation."] = "Profielen gekozen; los het model op (F5) om de benutting te zien.";
		dictionary["Same profile for all..."] = "Zelfde profiel voor alle...";
		dictionary["none yet: choose below or Optimize (F6)"] = "nog geen: kies hieronder of Optimaliseren (F6)";
		dictionary["Downward load = negative Fy. 70 kg = 0.687 kN."] = "Last omlaag = negatieve Fy. 70 kg = 0,687 kN.";
		dictionary["Downward load = negative Fz. 70 kg = 0.687 kN."] = "Last omlaag = negatieve Fz. 70 kg = 0,687 kN.";
		dictionary["without profiles: A = 1000 mm², steel"] = "zonder profielen: A = 1000 mm², staal";
		Nl = dictionary;
	}
}
