# Piano di SimBoost (da approvare)

## Struttura
- `Core`: regole, categorie, journal, ripristino. Non dipende da Windows: si prova anche su Linux con PC finti.
- `Windows`: unico punto che tocca il sistema.
- `App`: interfaccia WPF, utente normale.
- `Helper`: piccolo programma amministratore, avviato solo quando serve, con pochi comandi fissi.

## Come accorgersi che parte un gioco
| Soluzione | Costo | Giudizio |
|---|---|---|
| A. Controllo ogni 2 secondi, utente normale | Fino a 2-3 s di ritardo; CPU attesa minima, da misurare | **Consigliata** |
| B. Eventi di processo (ETW o WMI) in un componente elevato | Immediata, ma serve un programma amministratore sempre attivo | Più rischio per poco vantaggio |

Il ritardo di A non pesa: un gioco impiega molto di più a caricare. Se la misura mostrasse un costo di CPU alto, si rivede.

## Permessi (da confermare su Windows)
- Priorità dei propri processi e cambio di piano energetico: attesi senza amministratore. Non verificato.
- Sospensione USB: può servire l'amministratore. Non verificato.
- Misure con PresentMon: utente nel gruppo "Performance Log Users" (serve un amministratore una volta, poi probabilmente disconnettersi e rientrare).
- Windows Search (facoltativa, spenta): amministratore.

## Ripristino
Journal scritto su file temporaneo e poi rinominato. Prima della prima modifica si registra un avvio di ripristino al prossimo accesso, separato dall'avvio automatico dell'app, rimosso a ripristino finito. Se l'utente ha cambiato un valore dopo SimBoost, non si tocca.

## Dove si prova
1. **Linux (qui):** logica con simulazioni.
2. **GitHub Actions (Windows Server virtuale):** compilazione, test su processi finti, installer. Non è Windows 10/11 e non ha giochi, volante o GPU.
3. **PC veri:** tutto il resto, solo dopo il tuo ok.

Da ogni fase esce uno zip scaricabile da GitHub, con .NET incluso.

## Fasi
| Fase | Contenuto | Come la provi |
|---|---|---|
| 2 | Rilevamento di hardware, giochi, processi (sola lettura) | Apri l'app e controlli che i dati siano giusti |
| 3 | Journal e ripristino | Modalità simulazione; chiudi l'app a metà |
| 4 | Priorità in background e piano energetico | Con un gioco, guardando Gestione attività |
| 5 | Attività di Windows, diagnosi, tutorial | Premi ogni "Apri impostazione" |
| 6 | Misurazione A/B | Tre prove per lato |
| 7 | Installer e checklist per il PC del tuo amico | Installi e disinstalli |

Il piano di dettaglio (test per test) si scrive fase per fase, dopo l'approvazione.

## Rischi
- **Anti-cheat:** un gioco può negare l'accesso al processo. Si registra e si va avanti.
- **Volante:** la sospensione USB o i processi rallentati possono disturbare software sconosciuti. I processi sconosciuti non si toccano.
- **Guadagni piccoli o nulli:** la misurazione può dire "nessun miglioramento dimostrato".
- **Test lontani dall'hardware:** molti errori emergeranno solo sui PC veri.
- **App non firmata:** SmartScreen avvisa.
- **Repository pubblico:** codice e istruzioni sono visibili a tutti.

## Cose non verificate
- Nessuna pagina Microsoft trovata dice chiaramente se `Win32_ProcessStartTrace` richiede l'amministratore.
- Non so se volante e pedali contano come attività dell'utente, né se `SetThreadExecutionState` impedisce la manutenzione automatica. Da provare sul PC.
- Le pagine Microsoft sono state consultate solo tramite ricerca: la rete di questa sessione blocca learn.microsoft.com.

## Fonti
- https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-setthreadexecutionstate
- https://learn.microsoft.com/en-us/windows/win32/w8cookbook/automatic-maintenance
- https://raw.githubusercontent.com/GameTechDev/PresentMon/main/README.md
- https://raw.githubusercontent.com/GameTechDev/PresentMon/main/LICENSE.txt (testo di tipo MIT)
