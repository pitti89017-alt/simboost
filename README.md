# SimBoost

App desktop per Windows 10 e 11 che prepara il PC quando si avvia un simulatore di guida e rimette tutto com'era alla chiusura.

**Stato:** fase 3 di 7. Legge hardware, giochi e processi e **non modifica le impostazioni del PC**; il ripristino si prova con impostazioni finte. Vedi [STATO.md](STATO.md).

## Provarla
1. Su GitHub apri **Actions**, l'ultima esecuzione verde di **build**, e scarica **SimBoost-win-x64** (serve aver fatto l'accesso).
2. Estrai lo zip e avvia `SimBoost.exe`. Non serve installare .NET.
3. L'app non è firmata: se compare SmartScreen, scegli "Ulteriori informazioni" e poi "Esegui comunque", solo per lo zip scaricato da questo repository.
4. Premi **Esporta report** per salvare quello che ha rilevato. Rileggilo prima di condividerlo: elenca programmi e periferiche del PC.

## Provare il ripristino
1. Scheda **Ripristino**, premi **Avvia sessione di prova**: i valori finti cambiano.
2. Apri Gestione attività e termina `SimBoost.exe` (chiuderlo dalla X ripristina subito).
3. Riapri SimBoost: i valori tornano quelli di prima e il registro lo dice.
4. Ripeti, ma invece di riaprirlo riavvia il PC: al nuovo accesso il ripristino parte da solo.

Si possono provare anche **Ripristina tutto** e **Ctrl+Alt+R**.

Per toglierla: premi prima **Ripristina tutto**, cancella la cartella estratta e `%APPDATA%\SimBoost`.
