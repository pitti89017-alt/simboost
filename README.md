# SimBoost

Prepara il PC quando avvii un simulatore di guida e rimette tutto com'era quando lo chiudi. Windows 10 (22H2) e 11.

I guadagni di solito sono piccoli e nessuno è stato ancora misurato. SimBoost non invia nulla. Usa internet solo per aggiornarsi da sola, e solo se rispondi sì: cerca le versioni in questa pagina GitHub, ne controlla l'impronta e le installa quando non stai giocando (si spegne da "Altre opzioni").

## Installare
1. Scarica `SimBoost-Setup.exe` (artefatto **SimBoost-Setup** dell'ultima compilazione, nella scheda Actions di GitHub).
2. L'app non è firmata: se compare "Windows ha protetto il PC" (SmartScreen), premi **Ulteriori informazioni** e poi **Esegui comunque**, solo se il file viene da chi ti fidi.
3. Non serve l'amministratore e .NET è già incluso.

Parte in **simulazione**: scrive cosa farebbe e non cambia nulla. La scheda **Guida** spiega i primi passi.

## Ripristino
- Tutto torna com'era alla chiusura del gioco o di SimBoost e, dopo un crash o un riavvio, al successivo accesso.
- **Ctrl+Alt+R** o **Ripristina tutto** lo fanno subito.
- La disinstallazione ripristina prima di togliere il programma.

## Misurazione A/B
1. La prima volta: apri PowerShell come amministratore ed esegui il comando qui sotto, poi esci da Windows e rientra.

```powershell
Add-LocalGroupMember -SID S-1-5-32-559 -Member "$env:USERNAME"
```

2. Apri il gioco, scrivi il nome del suo eseguibile nella scheda **Misurazione** e premi **Ctrl+Alt+M** in pista.
3. Almeno 3 prove per configurazione, nell'ordine indicato (A B B A A B), cambiando le opzioni a gioco chiuso.

SimBoost non misura il ritardo reale tra volante e schermo.

## Prove sul PC vero
Segui [docs/PROVE-MANUALI.md](docs/PROVE-MANUALI.md) e manda la lista compilata con il report (**Esporta report**).

## Testi dei tutorial
Sono in `Tutorial SimBoost.md`, accanto all'eseguibile: si possono modificare senza ricompilare. Un aggiornamento li sovrascrive.

## Sviluppo

```bash
dotnet test tests/SimBoost.Core.Tests
```
