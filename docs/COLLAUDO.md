# GDRFirearms — verbale di collaudo 1.0

Stato iniziale: **da eseguire**. Ambiente di prova isolato; solo dati sintetici. Registrare commit, build, data, esecutore, esito (OK/KO/N/A motivato), evidenza priva di dati personali e ticket di correzione. Non dichiarare assenza di bug solo perché compila.

## Matrice funzionale

| ID | Prova | Risultato atteso | Esito |
|---|---|---|---|
| F01 | Login valido / errato | Accesso consentito o errore generico; dopo soglia lockout | ___ |
| F02 | MFA: codice corretto / errato; replay recupero | Accesso soltanto con fattore valido; recupero monouso | ___ |
| F03 | Cambio telefono tramite recupero | Nuovo fattore verificato prima del cambio; vecchio e codici precedenti invalidati | ___ |
| F04 | Emergenza console su admin di prova | Password resta necessaria; nuovo recupero; sessioni revocate; audit senza codici | ___ |
| F05 | Utente disattivato/eliminato, sessione aperta | Revoca effettiva; account non accede | ___ |
| F06 | Crea, cerca, modifica cliente | Validazioni, persistenza, ricerca; dati non duplicati involontariamente | ___ |
| F07 | Carica più documenti e allegati sintetici | Salvataggio coerente; anteprima/download; firma tipo file | ___ |
| F08 | Upload estensione falsa / file grande / antivirus offline | Rifiuto; nessun file orfano | ___ |
| F09 | Crea registrazione amministrativa di prova, annulla | Storico coerente; annullamento senza sovrascrivere originale | ___ |
| F10 | PDF con 1, 2, 5 blocchi e più documenti | Paginazione leggibile; documenti insieme se entrano in una pagina; firme finali | ___ |
| F11 | Riapertura originale e copia grafica | Originale invariato; copia aggiornata; verifica cifratura | ___ |
| F12 | Modifica anagrafica dopo registrazione | Originale storico invariato; rigenerazione rispetta controlli integrità | ___ |
| F13 | Audit modifica, annullamento, consultazione | Attore e ora corretti; niente password/OTP/chiavi; accesso limitato | ___ |
| F14 | Filtri, ordinamenti e paginazione storico | Risultati corretti, dati sintetici coerenti | ___ |
| F15 | Backup e restore isolato | Record, allegati, PDF, key ring, utenti e audit decifrabili | ___ |

## Matrice autorizzazioni (test da browser, due profili indipendenti)

| Risorsa | Anonimo | Employee | Admin con MFA |
|---|---|---|---|
| Dashboard | Negato | Consentito | Consentito |
| Anagrafiche ordinarie | Negato | Secondo permessi attuali | Consentito |
| Archivio documenti / allegati privati | Negato | Negato | Consentito |
| Storico operazioni / PDF | Negato | Negato | Consentito |
| Gestione utenti e audit | Negato | Negato | Consentito |
| Annullamento / ripristino amministrativo | Negato | Negato | Consentito secondo azione |
| Sicurezza account personale | Negato | Solo proprio | Solo proprio |

Verificare anche la creazione guidata: l'attuale ruolo Staff può avere accesso al modulo di acquisizione documenti; il titolare deve autorizzare esplicitamente questa funzione o restringerla prima del rilascio. Non cambiare i permessi di lavoro implicitamente. Verificare ogni URL direttamente, non soltanto la presenza di pulsanti. Per risorse legate a un cliente, provare ID e riferimenti incoerenti usando record sintetici; verificare risposte 403/404 e nessuna modifica DB. Verificare cookie Secure/HttpOnly/SameSite, logout, token antiforgery mancanti/alterati su POST, nessuna mutazione su GET, MFA prima di accesso amministrativo, header no-store, file non serviti da wwwroot, errori privi di dettagli interni. I test automatizzati delle policy non verificano autenticazione reale, logica di proprietà o tutti gli endpoint non MVC.

## Gate finale

- [ ] ReleaseCheck.ps1 completato; esaminare anche avvisi NuGet e feed indisponibili.
- [ ] Smoke test anonimo e matrice manuale completati.
- [ ] Nessun difetto bloccante/alto aperto; ogni eccezione motivata.
- [ ] Segreti assenti in sorgenti, Git (anche storia da esaminare), log e immagini.
- [ ] Docker costruito, avviato su staging Linux, DNS/TLS/antivirus/permessi verificati.
- [ ] Restore completo testato; verificata disponibilità delle chiavi e migrazione DP Windows/Linux.
- [ ] Cifratura volume e backup offsite; procedura di incidente testata.
- [ ] Registro e accordi privacy validati, decisione DPIA, retention definite.
- [ ] Firma di accettazione del titolare e del responsabile tecnico: ___ / ___; data ___; commit ___
