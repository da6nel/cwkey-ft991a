## CWKey 0.9.14 FT-991A – Testversion

**Vorabversion zum Ausprobieren.** Die aktuelle Vollversion bleibt 0.9.12. Die Testversion wird über die bestehende Version installiert; Einstellungen, Makros und Logbuch bleiben erhalten.

### Behoben in 0.9.14
- **QSO-Assistent:** Ab der zweiten schon gearbeiteten Station konnte die Anzeige hängen bleiben (nur in 0.9.13). Wer die 0.9.13 installiert hat, sollte auf diese Version wechseln.
- **Vollbild:** Nach dem Minimieren und Zurückholen blieb das Fenster stehen und zeigte nichts Neues mehr an.
- **Knopf „–“ im Vollbild entfernt.** Minimieren geht weiter über das Symbol in der Windows-Leiste oder mit Windows + D.

### Neu seit 0.9.13: der QSO-Assistent
- **Dein Log hilft mit:** Steht die Station schon im Log, zeigt der rote Balken jetzt auch, wann und auf welchem Band ihr zuletzt gefunkt habt. Name, QTH und Locator werden gleich eingetragen, auch ohne QRZ.com und ohne Internet. „alle 3 ›“ öffnet das Logbuch mit genau diesen QSOs.
- **Mehr aus dem Text:** QTH mit mehreren Wörtern („BAD ELSTER“), „QTH NR DRESDEN“, „UR SIGS 579“, „RST 5 7 9“ und der **Locator** werden erkannt. Der Locator ist jetzt ein eigenes Feld, die Entfernung richtet sich danach, und er geht mit ins Log (ADIF-Feld GRIDSQUARE).
- **Mehrfach Gehörtes zählt:** Kommt ein Name einmal falsch an, gewinnt der, der öfter gleich gelesen wurde. Über jedem Feld steht, woher der Wert stammt: „gehört 2×“, „aus Log“ oder „QRZ.com“. Ein **gestrichelter Rand** heißt: erst einmal gehört, lieber noch prüfen. Was du selbst schreibst, bleibt immer stehen.
- **Rapport vorschlagen:** Aus S-Meter und Rauschabstand kommt ein Vorschlag wie „579?“. Eingetragen wird er nur, wenn du ihn anklickst, und nur für diese Station. Danach steht wieder dein gewohnter Rapport da.
- **Ans Loggen erinnern:** Nach 73 oder SK erscheint „73 gehört, noch nicht im Log“, und LOG QSO leuchtet. Nur optisch, kein Ton; geloggt wird erst mit deinem Klick.
- **Aufgeräumt:** Name und QTH stehen nur noch einmal da, das Land steht oben rechts. Im Contest bleibt der Assistent, wie er war.

### Behoben in 0.9.13
- Beim Wechsel der Makro-Ebene bleibt im Assistenten stehen, was du von Hand eingetragen hast.
- In der Zeile „TX ›“ fehlte zwischen zwei Aussendungen das Leerzeichen.

**Noch nicht am echten FT-991A geprüft:** vor allem, ob der Rapportvorschlag zu deinem Höreindruck passt und ob die Erinnerung zur richtigen Zeit kommt. Rückmeldungen dazu helfen am meisten.

![QSO-Assistent: Station aus dem Log, im QSO, nach 73](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.14-test/neu-1-qso-assistent.png)
![Hauptfenster](https://github.com/da6nel/cwkey-ft991a/releases/download/v0.9.14-test/neu-2-hauptfenster.png)
