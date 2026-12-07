# Modulo Privacy e GDPR

Riservato agli amministratori. Il fascicolo `docs/GDPR.md` è incorporato in compilazione: aggiornamenti del documento richiedono una nuova build. La sua presenza non dimostra l'approvazione del titolare.

## Informativa approvata
Fornire il PDF effettivamente approvato dal titolare (non contenente dati di clienti), fuori dal repository, da wwwroot e dallo storage allegati. Impostare `Privacy:ApprovedNoticePath` con un percorso assoluto. In sviluppo usare user-secrets; in produzione montare un file privato in sola lettura nel container app e impostare `Privacy__ApprovedNoticePath` al percorso interno. Limitare scrittura all'amministratore host e lettura al processo app. Il file è scaricabile solo da Admin. Non inserire l'informativa nella cartella pubblica. Il modulo non pubblica automaticamente l'informativa verso visitatori/clienti.

## Registro richieste
Usare esclusivamente un riferimento interno pseudonimo e un esito sintetico. La corrispondenza e la verifica dell'identità vanno gestite fuori dal registro attraverso canali approvati. Nessuna cancellazione automatica; definire e applicare una retention anche per questo registro e per l'audit. Il termine di un mese o tre mesi è indicativo; il titolare verifica le scadenze effettive e l'applicabilità della proroga. L'audit registra l'evento e l'ID, non le note. Il registro non sostituisce la risposta all'interessato.

## Collaudo
Con database di test: migrazione AddPrivacyRequests, avvio, accesso Admin (anche MFA), verifica sidebar e sezioni, creazione richiesta fittizia, modifica, chiusura, proroga comunicata nei termini, date non valide, scadenze, conflitto aggiornamenti, verifica eventi Privacy e GDPR e Consultazioni nell'audit. Provare gli stessi URL come Employee e anonimo; POST autenticato senza token CSRF deve essere respinto. Testare download informativa con file approvato e senza file configurato. Non inserire dati reali in test. Verificare Docker build e mantenere il PDF privato nel backup di configurazione. Il codice non effettua notifiche o cancellazioni automatiche.
