# Fase 7: installer, rifinitura, prove

- `Core`: profili per gioco, importazione della configurazione (le modifiche vere restano spente), comando di avvio automatico, controllo più leggero a riposo.
- `App`: tray, avvio con Windows facoltativo, interruttore grande, profili, esporta/importa, scheda Guida al primo avvio, report con registro e misure, `--tray` e `--quit`.
- Installer Inno Setup per il solo utente (nessun amministratore); la disinstallazione chiude l'app, ripristina e si ferma se il ripristino non riesce.
- CI: installa, usa e disinstalla a sessione aperta; misura CPU e RAM a riposo.
- `docs/PROVE-MANUALI.md`: checklist per il PC vero e per quello dell'amico.
