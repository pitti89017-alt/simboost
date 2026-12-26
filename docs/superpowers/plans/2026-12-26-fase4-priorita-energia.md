# Fase 4: priorità e piano energetico

- `Core`: `Planner` (cosa cambiare), `SessionController` (inizio, durante, fine), figli che ereditano Below Normal, simulazione predefinita.
- `Windows`: priorità, EcoQoS, piano energetico, sospensione USB, tutto tramite journal.
- `App`: opzioni, ciclo ogni 3 secondi, scelta della categoria dalla scheda Processi.
- Le modifiche vere partono spente (`realMode: false`).
- Piani energetici: nessuna API non documentata. Se "Prestazioni elevate" non esiste, si avvisa di impostare a mano la modalità.
- CI: prova vera su processi finti e sul piano energetico della macchina usa e getta.
