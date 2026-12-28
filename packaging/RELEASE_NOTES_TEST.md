## CWKey 0.9.12 FT-991A – Testversion

**Vorabversion zum Ausprobieren.** Die aktuelle Vollversion bleibt 0.9.11. Die Testversion wird über die bestehende Version installiert; Einstellungen, Makros und Logbuch bleiben erhalten.

### Neu am 28. Dezember
- **Neues Logo:** „CW“ auf einer Leuchttaste wie im Programm, auf Desktop, Taskleiste, Titelzeile und im Installer. Eine vorhandene Desktop-Verknüpfung wird beim Installieren erneuert.
- **Eingabefelder:** Sendetext, Rufzeichen, WPM und die Felder im QSO-Assistenten stehen jetzt senkrecht mittig.
- **Knöpfe in Großbuchstaben:** im ganzen Programm und in allen vier Sprachen. „Leeren“ über dem dekodierten Text sieht jetzt aus wie die Knöpfe daneben.
- **DX-Alarm, WWA-Liste und „Aufnahme öffnen“:** Auch dahinter wird das Hauptfenster abgedunkelt. Ein Doppelklick auf eine gemeldete Station stellt Frequenz und Rufzeichen ein und schließt das Fenster. **Esc** stoppt auch hier das Senden.
- **Leere Wunschliste:** Die Beispielzeilen sind jetzt deutlich als Beispiel gekennzeichnet.
- **Windows-Programmliste:** Dort steht jetzt „CWKey FT-991A Edition“ mit DA6NEL als Herausgeber. „Quellcode“ und „Projektseite“ im Info-Fenster führen zu dieser GitHub-Seite; Ivan IZ0JNY und Costantino IC8TEM bleiben als ursprüngliche Entwickler genannt.
- **Update-Leiste:** Gibt es eine neue Vollversion, steht oben eine grüne Leiste mit **„Herunterladen“** und **„Was ist neu?“**. Mit ✕ verschwindet sie bis zum nächsten Start; oben rechts bleibt ein leuchtender Knopf, der sie wieder öffnet.
- **S-Meter „Flachinstrument“:** vierte Auswahl unter ⚙ › Anzeige, mit waagerechter Skala und den Farben der Frequenzanzeige. Standard, Zeiger und LCD bleiben.
- **Bernstein-LCD beleuchtet:** Die Frequenzanzeige hat jetzt dasselbe Licht wie das Zeigerinstrument.
- **⚙ › Anzeige wirkt sofort:** Frequenzanzeige, S-Meter, Farben, Schrift, Zoom und Helligkeit ändern sich beim Auswählen, ohne Neustart. „Speichern“ behält sie, „Abbrechen“ stellt den alten Stand wieder her. Nur die Sprache braucht noch einen Neustart.
- **Logbuch:** Das Hauptfenster dahinter wird abgedunkelt, auch beim Contest-Logbuch. **Esc** stoppt das Senden auch dann, wenn das Logbuch vorn ist.
- **Behoben:** Der Zeiger des S-Meters ragt an den Anschlägen nicht mehr über das Zifferblatt hinaus.

### Neu seit dem 26. Dezember
- **Vollbild:** **F11** oder der Knopf ⛶ oben rechts. Titelzeile und Windows-Leiste verschwinden, nur der Bildschirm mit CWKey wird gefüllt. Zurück geht es mit **„Vollbild beenden“** an derselben Stelle oder wieder mit F11; daneben sitzt „–“ zum Minimieren. **Esc** bleibt allein für den Sende-Stopp. CWKey startet beim nächsten Mal so, wie du es verlassen hast.
- **Tempo vom Funkgerät:** Das WPM-Feld übernimmt beim Verbinden das Tempo des FT-991A und folgt, wenn du es am Gerät verstellst. Änderst du es in CWKey, stellt CWKey das Gerät wie bisher beim nächsten Senden um.
- **AFC pausiert bei Split und XIT** und während des Sendens, damit die Sendefrequenz nicht mitwandert.
- **Aufnahme öffnen:** Mit **„Öffnen …“** über dem dekodierten Text liest CWKey WAV- und MP3-Dateien, auch ohne Funkgerät, zum Beispiel die eigenen „● Rec“-Aufnahmen. Es dekodiert zuerst das stärkste Signal; ein Klick auf eine andere Spur dekodiert diese. Der Text lässt sich kopieren und speichern.
- **DX-Alarm mit eigener Wunschliste:** Knopf **„DX“**, eine Station je Zeile, auch mit Platzhaltern (`VP8*`). Wird eine davon in CW gemeldet (Reverse Beacon Network, Cluster oder selbst gehört) und fehlt sie auf diesem Band noch im Log, erscheint eine blaue Leiste. Klick stellt Frequenz und Rufzeichen ein. Nur optisch, kein Ton.
- **Farben für gearbeitete Stationen:** Erkannte Rufzeichen sind **grün** (neu), **gelb mit ✓** (auf einem anderen Band gearbeitet) oder **rot mit ⚠** (auf diesem Band schon gearbeitet, im Contest Dupe). Grau heißt: nicht in der Rufzeichen-Datenbank. Die Farben gelten auch im Wasserfall und im Skimmer; abschalten unter ⚙ › Operator › QSO-Assistent › „Farben für gearbeitete Stationen“.
- **CQ-Automatik wartet auf das ganze Rufzeichen:** Bisher konnte sie zu früh stoppen und aus EA8ARI ein „EA8A“ machen. Jetzt zählen nur fertige Rufzeichen; das letzte Wort gilt erst nach 2,5 Sekunden Ruhe als fertig. Klebt der Rest des eigenen CQ am Rufzeichen („KIU3NAP“) oder steht ein falsches Leerzeichen darin („K 0LB“), wird das berichtigt.
- **CQ-Automatik ruft nicht mehr dazwischen:** Kommt am Ende der Pause noch Text an, wartet sie bis zu 10 Sekunden länger. Beginnt jemand erst kurz vor dem Ende der Pause, hat der Decoder noch nichts gelesen; dann hilft eine längere Pause (⚙ › Makros). Beides gilt, solange ⚙ › Makros › „Stoppen, sobald jemand antwortet“ eingeschaltet ist. *Regeln von Ivan IZ0JNY, mit Erfahrungen von Yasu JI0VIF.*
- **Lange CW-Texte:** Texte über 49 Zeichen (zum Beispiel ein ausführlicher Rapport) gehen in Stücken an das FT-991A. CWKey wartet jetzt vor jedem Stück, bis das Gerät fertig gesendet hat, und wiederholt es einmal, wenn das Gerät nicht sendet. Zwischen den Stücken entsteht eine kurze Pause.
- **SWR-Abschaltung:** Ein einzelner falscher Messwert bricht das Senden nicht mehr ab. Zwei echte Messungen hintereinander über der Grenze stoppen es weiterhin.

**Noch nicht am echten FT-991A geprüft** sind vor allem CQ-Automatik, lange Texte, SWR-Abschaltung, Tempo, AFC-Pause und das Vollbild unter Windows mit zwei Monitoren. Rückmeldungen dazu helfen am meisten.

*Dank an Ivan IZ0JNY (Aufnahmen öffnen in CWK Aurora) und Yasu JI0VIF (Tempo vom Gerät, AFC-Pause), von denen diese Ideen stammen.*

![Beleuchtete Frequenzanzeige mit Zeiger und Flachinstrument](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.12-test/neu-4-anzeigen.png)
![Update-Leiste](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.12-test/neu-5-update.png)
![Vollbild mit DX-Alarm und farbigen Rufzeichen](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.12-test/neu-1-vollbild.png)
![Aufnahme öffnen](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.12-test/neu-2-aufnahme.png)
![DX-Alarm](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.12-test/neu-3-dx-alarm.png)

### Neu seit dem 22. Dezember
- **🇫🇷 Französisch als vierte Sprache** neben Deutsch, Englisch und Italienisch: Hauptfenster, Einstellungen, Hinweise, „Einrichtung prüfen“, Logbuch, Contest, WWA-Aktion und Meldungen.
- **Installer auf Französisch:** Wer dort „Français“ wählt, bekommt CWKey auf Französisch sowie die französische Einrichtungsanleitung und das französische Handbuch im Startmenü.
- **DA6NEL Mono mit französischen Zeichen:** à â ç é è ê ë î ï ô ù û ÿ œ æ « », groß und klein, in allen drei Stärken.
- **S-Meter „LCD“:** Das Wort „Spitze“ erscheint jetzt in der gewählten Sprache.
- **Logbuch:** Die Spalten „RST S / RST E“ heißen auf Englisch, Italienisch und Französisch jetzt passend zur Sprache.

### So schaltest du um
**⚙ › Anzeige › „Lingua / Language / Sprache / Langue“ › Français**, speichern und CWKey neu starten. Zurück geht es auf demselben Weg (⚙ › **Affichage**).

### Gut zu wissen
- Eigene Makros bleiben unverändert. Nur die mitgelieferten Namen auf den Tasten werden übersetzt; gesendet wird überall dasselbe.
- Der **Lizenzwächter** kennt nur die deutschen Klassen. Im französischen Programm steht das direkt dabei: Außerhalb Deutschlands bleibt die Klasse leer.
- Die Ländernamen in der WWA-Liste bleiben deutsch.
- Die französischen Handbücher zeigen und nennen noch die **englische** Oberfläche.
- Die Übersetzung hat noch kein französischsprachiger Funkamateur gegengelesen. Hinweise sind willkommen.

---

### 🇫🇷 En français
**Version d’essai avec interface française.** Télécharger `CWKey-0.9.12-Test-Setup.exe`, choisir « Français » à l’installation, ou plus tard ⚙ › « Lingua / Language / Sprache / Langue » › **Français**, puis enregistrer et redémarrer CWKey. Les réglages, les macros et le carnet sont conservés. Nouveau aussi : plein écran (F11), vitesse reprise du transceiver, ouverture d’enregistrements WAV et MP3, alerte DX avec liste de souhaits et couleurs pour les stations déjà contactées. Hors d’Allemagne, laisser la classe de licence sur « non choisie ». Les corrections de traduction sont les bienvenues : da6nel@darc.de

### So sieht die französische Oberfläche aus
*Die Bilder sind am Rechner mit einem nachgebildeten Funkgerät aufgenommen, deshalb steht oben „TCI“ statt „CAT“.*

![Hauptfenster](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.12-test/fr-1-fenetre-principale.png)
![Contest](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.12-test/fr-2-contest.png)
![Einstellungen](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.12-test/fr-3-reglages.png)
![Einrichtung prüfen](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.12-test/fr-4-verifier.png)
