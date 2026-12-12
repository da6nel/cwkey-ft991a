# CQ automatic / CQ-Automatik – notes for CWK PRO

Suggested by Rien Aarden, PA7RA (FTDX101MP, CWK PRO 1.4): repeat the CQ macro on F1 with a listening pause.
Built and tested first in the CWKey FT-991A Edition 0.9.3 (DA6NEL). Ivan decides whether and how to take it over;
nothing here touches the CWK PRO repository.

## Files

| File | What it is | For CWK PRO |
|---|---|---|
| `src/HfSunSdr.Core/Morse/CqRepeat.cs` | State machine: call → pause → next call, limits, answer, stop reasons. No UI, no language, no radio. | can be copied 1:1 |
| `tests/HfSunSdr.Tests/CqRepeatTests.cs` | 7 xUnit tests | can be copied 1:1 |
| `src/HfSunSdr.App/MainWindow.CqAuto.cs` | UI glue: ↻ in the F1 key, green bar above the macros, progress bar, stop rules | as a model; texts below in the 6-language format |
| `src/HfSunSdr.Core/Settings/AppSettings.cs` | `CqPauseS` = 5, `CqMaxCalls` = 10, `CqMaxMin` = 10, `CqStopOnAnswer` = true, `CqAllBanks` = false | 5 properties |

## Wiring (4 places)

1. **Start/stop:** ↻ toggle inside the F1 key, or Shift + F1 → `_cq.Start(now)`. `SendRequested` → send the macro F1.
2. **End of transmission:** where the TX panel is closed (`EndTx` in our code) → `_cq.TxFinished(now)`. The pause starts there, so it is right at any speed.
3. **Timer** (every ~120 ms) → `_cq.Tick(now)`; decoded text that arrives during the pause → `_cq.Heard(text, now, findCall)`. `findCall` returns a callsign that is not mine (we use cty.dat), or null.
4. **Stop:** Esc/Stop → `User`; typing in the send box → `Typing`; another macro → `OtherMacro`; Log QSO → `Logged`; frequency moved more than 100 Hz → `Tuned`; SWR stop → `Swr`; radio not ready → `TxFailed`.

The limits (calls and minutes) are always on: it helps when calling CQ, it is not unattended operation.

## Texts in the CWK PRO format `Lang.T(it, en, es, fr, ru, de)`

```csharp
// ↻ button tooltip
Lang.T("CQ automatico: ripete F1 con una pausa d'ascolto (Maiusc + F1). Esc ferma",
       "CQ automatic: repeats F1 with a listening pause (Shift + F1). Esc stops",
       "CQ automático: repite F1 con una pausa de escucha (Mayús + F1). Esc detiene",
       "CQ automatique : répète F1 avec une pause d'écoute (Maj + F1). Échap arrête",
       "Авто-CQ: повторяет F1 с паузой для приёма (Shift + F1). Esc останавливает",
       "CQ-Automatik: wiederholt F1 mit Hörpause (Umschalt + F1). Esc stoppt")

// settings: heading and rows
Lang.T("CQ automatico (F1)", "CQ automatic (F1)", "CQ automático (F1)", "CQ automatique (F1)", "Авто-CQ (F1)", "CQ-Automatik (F1)")
Lang.T("Pausa tra le chiamate (s)", "Pause between calls (s)", "Pausa entre llamadas (s)", "Pause entre les appels (s)", "Пауза между вызовами (с)", "Pause zwischen den Rufen (s)")
Lang.T("Si attiva con ↻ nel tasto F1 o con Maiusc + F1. La pausa comincia quando la chiamata è finita.",
       "Switch on with ↻ in the F1 key or Shift + F1. The pause starts when the call has been sent.",
       "Se activa con ↻ en la tecla F1 o con Mayús + F1. La pausa empieza cuando termina la llamada.",
       "S'active avec ↻ dans la touche F1 ou Maj + F1. La pause commence quand l'appel est terminé.",
       "Включается кнопкой ↻ в клавише F1 или Shift + F1. Пауза начинается после окончания вызова.",
       "Einschalten mit ↻ im F1-Knopf oder Umschalt + F1. Die Pause beginnt, wenn der Ruf zu Ende gesendet ist.")
Lang.T("Al massimo chiamate", "At most calls", "Como máximo llamadas", "Au plus appels", "Не более вызовов", "Höchstens Rufe")
Lang.T("Al massimo minuti", "At most minutes", "Como máximo minutos", "Au plus minutes", "Не более минут", "Höchstens Minuten")
Lang.T("È un aiuto per chiamare CQ, non un funzionamento senza operatore: resta alla stazione. Per questo finisce sempre dopo le chiamate o i minuti impostati.",
       "It helps when calling CQ, it is not unattended operation: stay at the station. That is why it always ends after the set calls or minutes.",
       "Es una ayuda para llamar CQ, no un funcionamiento sin operador: quédate en la estación. Por eso termina siempre tras las llamadas o los minutos fijados.",
       "C'est une aide pour appeler CQ, pas un fonctionnement sans opérateur : reste à la station. C'est pourquoi il s'arrête toujours après les appels ou minutes réglés.",
       "Это помощь при вызове CQ, а не работа без оператора: оставайся у станции. Поэтому она всегда заканчивается после заданного числа вызовов или минут.",
       "Die Automatik hilft beim CQ-Rufen, sie ist kein unbeaufsichtigter Betrieb: Bleib an der Station. Deshalb endet sie immer nach der eingestellten Zahl an Rufen oder Minuten.")
Lang.T("Fermati quando qualcuno risponde", "Stop when someone answers", "Detener cuando alguien responde", "Arrêter quand quelqu'un répond", "Остановить, когда кто-то отвечает", "Stoppen, sobald jemand antwortet")
Lang.T("Un nominativo decodificato nella pausa ferma l'automatico e va nella casella del nominativo.",
       "A callsign decoded in the pause stops the automatic and goes to the callsign box.",
       "Un indicativo decodificado en la pausa detiene el automático y va a la casilla del indicativo.",
       "Un indicatif décodé pendant la pause arrête l'automatique et va dans la case de l'indicatif.",
       "Позывной, принятый во время паузы, останавливает авто-CQ и попадает в поле позывного.",
       "Ein in der Pause dekodiertes Rufzeichen stoppt die Automatik und kommt ins Rufzeichenfeld.")
Lang.T("Anche F1 dei livelli 2 e 3", "Also F1 of levels 2 and 3", "También F1 de los niveles 2 y 3", "Aussi F1 des niveaux 2 et 3", "Также F1 уровней 2 и 3", "Auch F1 der Ebenen 2 und 3")

// green bar
Lang.T("CQ automatico", "CQ automatic", "CQ automático", "CQ automatique", "Авто-CQ", "CQ-Automatik")
Lang.T($"{n}ª chiamata · prossima tra {s} s · ancora {left} chiamate / {min} min",
       $"call {n} · next in {s} s · {left} calls / {min} min left",
       $"llamada {n} · siguiente en {s} s · quedan {left} llamadas / {min} min",
       $"appel {n} · suivant dans {s} s · encore {left} appels / {min} min",
       $"вызов {n} · следующий через {s} с · осталось {left} вызовов / {min} мин",
       $"{n}. Ruf · nächster in {s} s · noch {left} Rufe / {min} min")
Lang.T($"{n}ª chiamata in trasmissione · ancora {left} chiamate / {min} min",
       $"sending call {n} · {left} calls / {min} min left",
       $"transmitiendo llamada {n} · quedan {left} llamadas / {min} min",
       $"appel {n} en émission · encore {left} appels / {min} min",
       $"передаётся вызов {n} · осталось {left} вызовов / {min} мин",
       $"{n}. Ruf wird gesendet · noch {left} Rufe / {min} min")
Lang.T("Esc, testo, altra macro o sintonia ferma", "Esc, typing, other macro or tuning stops", "Esc, escribir, otra macro o sintonizar detiene",
       "Échap, saisie, autre macro ou accord arrête", "Esc, ввод текста, другой макрос или перестройка останавливают", "Esc, Tippen, anderes Makro oder Abstimmen stoppt")
Lang.T("Stop", "Stop", "Detener", "Stop", "Стоп", "Stopp")

// answer
Lang.T("CQ automatico finito", "CQ automatic ended", "CQ automático terminado", "CQ automatique terminé", "Авто-CQ завершён", "CQ-Automatik beendet")
Lang.T($"dopo la {n}ª chiamata: risposta di {call}", $"after call {n}: answer from {call}", $"tras la llamada {n}: respuesta de {call}",
       $"après l'appel {n} : réponse de {call}", $"после вызова {n}: ответ от {call}", $"nach dem {n}. Ruf: Antwort von {call}")
Lang.T("il nominativo è nella casella", "the callsign is in the box", "el indicativo está en la casilla", "l'indicatif est dans la case", "позывной в поле", "Rufzeichen steht im Feld")

// other endings: "CQ automatic ended: {why}"
Lang.T($"CQ automatico finito: {why}", $"CQ automatic ended: {why}", $"CQ automático terminado: {why}", $"CQ automatique terminé : {why}", $"Авто-CQ завершён: {why}", $"CQ-Automatik beendet: {why}")
Lang.T($"{n} chiamate fatte", $"{n} calls made", $"{n} llamadas hechas", $"{n} appels faits", $"{n} вызовов сделано", $"{n} Rufe gesendet")
Lang.T("tempo massimo raggiunto", "maximum time reached", "tiempo máximo alcanzado", "durée maximale atteinte", "достигнуто максимальное время", "Höchstdauer erreicht")
Lang.T("testo digitato", "text typed", "texto escrito", "texte saisi", "введён текст", "Text getippt")
Lang.T("altra macro", "other macro", "otra macro", "autre macro", "другой макрос", "anderes Makro")
Lang.T("QSO registrato", "QSO logged", "QSO registrado", "QSO enregistré", "QSO записан в журнал", "QSO geloggt")
Lang.T("frequenza cambiata", "frequency changed", "frecuencia cambiada", "fréquence changée", "частота изменена", "Frequenz verstellt")
Lang.T("radio non collegata", "radio not connected", "radio no conectada", "radio non connectée", "трансивер не подключён", "Funkgerät nicht verbunden")
Lang.T("fermato", "stopped", "detenido", "arrêté", "остановлен", "gestoppt")
Lang.T("CQ automatico solo al livello 1 (⚙ › Macro)", "CQ automatic only on level 1 (⚙ › Macros)", "CQ automático solo en el nivel 1 (⚙ › Macros)",
       "CQ automatique seulement au niveau 1 (⚙ › Macros)", "Авто-CQ только на уровне 1 (⚙ › Макросы)", "CQ-Automatik nur auf Ebene 1 (⚙ › Makros)")
```

The Spanish, French and Russian texts are my translations: please check them, like the others in CWK PRO.
