# GDRFirearms — fascicolo privacy e sicurezza

**Versione 1.0, bozza per approvazione del titolare.** Documento operativo da completare con i dati effettivi; non attesta conformità legale. Non sostituisce l'informativa già in uso o eventuali registri obbligatori dell'attività. Non inserire dati reali di clienti in questo file o nel repository.

## 1. Ruoli e perimetro

Titolare: GDRFirearms (ragione sociale, sede, contatto privacy, eventuale DPO da confermare). Referente incidenti: [nome/recapito]. Fornitore software: [contraente]. Se il fornitore tratta dati per assistenza, hosting, backup o manutenzione su istruzioni del titolare, formalizzare art. 28; verificare anche il ruolo del provider e degli eventuali sub-responsabili. Se fornisce soltanto software senza accesso ai dati, non presumere automaticamente il ruolo di responsabile. Hosting: [paese, provider, data center, contratto, trasferimenti]. Autorizzati: amministratori nominativi; operatori secondo mansioni; no account condivisi. Riesame accessi all'assunzione, cambio ruolo, cessazione e periodicamente.

## 2. Registro attività di trattamento — art. 30 (bozza)

| Trattamento | Interessati e dati | Finalità e base da confermare | Destinatari / conservazione |
|---|---|---|---|
| Anagrafica | Clienti; nominativo, nascita, indirizzo, contatti | Gestione rapporto; art. 6(1)(b) ove necessario; obblighi specifici art. 6(1)(c) da individuare | Personale autorizzato; autorità se dovuto; termine [___] |
| Documenti e allegati | Clienti; riferimenti e copie di documenti | Adempimenti normativi da individuare puntualmente; raccogliere solo ciò che è necessario | Amministratori autorizzati; destinatari previsti per legge; termine [___] |
| Archivio e PDF | Clienti; informazioni di registrazione e documenti associati | Documentazione amministrativa/contrattuale; obblighi applicabili da specificare | Autorizzati; autorità se previsto; termine [___] |
| Utenti e audit | Operatori; account, ruoli, accessi e modifiche | Sicurezza, responsabilizzazione; base art. 6 da documentare, valutazione bilanciamento se pertinente | Referenti autorizzati; termine [___] |
| Hosting e backup | Categorie sopra; copie cifrate | Continuità e sicurezza del servizio | Provider/responsabili autorizzati; localizzazione [___]; RPO/RTO e retention [___] |
| Sito pubblico | Visitatori; log tecnici e, se presente, contatti | Erogazione sito e risposte; base da definire; analisi separata cookie/strumenti terzi | Provider e destinatari effettivi; termine [___] |

Completare per ciascuna riga: contatti titolare/DPO se previsto; categorie di destinatari; trasferimenti extra SEE e garanzie; termini o criteri per cancellazione; misure sezione 4. Non assumere che tutte le copie siano obbligatorie o che un'autorizzazione sia automaticamente un dato art. 9/10. Valutare se allegati possano contenere dati ulteriori, es. informazioni sanitarie o giudiziarie, e verificare presupposti specifici prima di trattarli.

## 3. Informativa e diritti

Confrontare l'informativa esistente con art. 13/14: identità/contatti titolare, DPO ove applicabile, finalità e basi distinte, interessi legittimi se usati, destinatari, trasferimenti, retention, diritti e reclamo al Garante, obbligatorietà del conferimento e conseguenze, eventuali decisioni automatizzate. Indicare il canale di richiesta. La firma di presa visione non equivale a consenso generale. Non basare su consenso trattamenti necessari per legge o contratto. Usare consensi separati solo se effettivamente richiesti.

Procedura: registrare richiesta e data; verificare identità in modo proporzionato; verificare diritto e basi di eventuali limitazioni; esportare/rettificare/limitare/cancellare quando consentito; proteggere dati di terzi e motivare eventuali rifiuti. Risposta di norma entro un mese, prorogabile di altri due mesi per complessità/numero con comunicazione motivata entro il primo mese. Non cancellare indiscriminatamente registrazioni che devono essere conservate; non far riapparire dati cancellati a seguito di restore. Registro richieste: riferimento, date, tipo, decisione, motivazione, operatore, esito.

## 4. Misure tecniche e organizzative — art. 32

| Misura | Evidenza da conservare |
|---|---|
| Identity, MFA amministratori, ruoli, revoca | Test login, recupero, matrice accessi, elenco autorizzati |
| Cifratura AES-GCM di file/PDF | Test roundtrip, manomissione, conversione e recupero; chiavi separate |
| Volume cifrato di database/storage/log/chiavi | Evidenza host effettivo, cifratura snapshot e swap, ACL; SQL leggibile da utente DB autorizzato |
| TLS, segmentazione, hardening | Config e test porta/rete, proxy noto, patching, accessi SSH, aggiornamenti antivirus |
| Backup e continuità | Pianificazione, copia offsite, chiave di recupero offline, test restore e report periodici |
| Audit | Consultazioni e modifiche; accesso ristretto e retention; alert su fallimenti, protezione log da manomissione |
| Sviluppo e manutenzione | Test con dati fittizi, revisione codice, scansione dipendenze/secret, aggiornamenti e ticket |
| Organizzazione | Istruzioni scritte, formazione, verifica autorizzazioni, gestione incidenti, NDA/riservatezza |

Distinguere misura prevista da misura verificata. Chiavi applicative/DP disponibili al servizio: non proteggono da compromissione live dell'intero server. Non includere chiavi o password nell'evidenza.

## 5. Conservazione e cancellazione

Il titolare determina e documenta per ciascun trattamento obbligo/finalità, termine, evento iniziale, eventuale contenzioso/hold, cancellazione e responsabile. Validare norme settoriali con consulente; non adottare termini standard arbitrari. Valutare copie di allegati, dati storici, snapshot audit, soft delete, versioni PDF, vecchi backup, log e chiavi. Soft delete non è cancellazione definitiva. Programmare riesame e cancellazione sicura in ogni sistema, incluse copie scadute; eventuale impossibilità di cancellare selettivamente backup immutabili richiede retention limitata e regole per restore. Nessun job distruttivo viene attivato prima della decisione.

## 6. Gestione delle violazioni — art. 33/34

Chi rileva perdita, furto, divulgazione, modifica o indisponibilità non autorizzata avvisa subito referente titolare e tecnico, senza diffondere segreti. Isolare i sistemi compromessi, preservare evidenze con accessi limitati, bloccare credenziali, valutare estensione, interessati e conseguenze. Il responsabile avvisa il titolare senza ingiustificato ritardo. Il titolare valuta il rischio, documenta anche le violazioni non notificate; se il rischio non è improbabile notifica al Garante senza ritardo e ove possibile entro 72 ore dalla conoscenza, motivando ritardi. Se rischio elevato, comunicazione agli interessati senza ritardo salvo condizioni di esenzione art. 34. Aggiornare le informazioni anche in fasi. Ripristinare da copia verificata, ruotare credenziali compromesse, registrare azioni e lezioni apprese.

Modello registro incidenti: ID; data/ora conoscenza; segnalante; natura; categorie/numero stimato interessati e record; conseguenze; rischio/motivazione; misure; notifiche e orari; contatto; chiusura/responsabile. Evitare identificativi superflui.

## 7. Valutazione rischio e screening DPIA — art. 35

Analizzare accesso illecito a identità, indirizzi e documenti, abuso account, perdita di chiavi, consultazioni indebite, indisponibilità e incoerenza dei dati. Per ciascuno stimare probabilità/impatto prima e dopo controlli; assegnare responsabile, scadenza, evidenze, rischio residuo. Valutare natura, scala, categorie dati, interconnessioni e criteri Garante/EDPB, incluso eventuale trattamento art. 9/10, soggetti vulnerabili o monitoraggio. L'archivio può avere conseguenze rilevanti per sicurezza personale: non escludere DPIA sulla sola base delle dimensioni dell'attività. Documentare decisione motivata [___]. Se probabile rischio elevato, DPIA prima del trattamento; se rischio elevato residuo non mitigabile, valutare consultazione preventiva art. 36. Riesame dopo cambiamenti significativi.

## 8. Bozza accordo responsabile art. 28 (se applicabile)

Parti e durata: [titolare] affida a [responsabile] per [durata] hosting, assistenza e manutenzione, nei limiti del servizio e istruzioni documentate. Oggetto, natura/finalità, categorie interessati/dati: sezioni 1–2, limitate alle attività effettivamente affidate. Il titolare determina finalità, basi, istruzioni lecite e risponde agli interessati. Il responsabile tratta soltanto su istruzioni documentate, incluse quelle sui trasferimenti, salvo obbligo normativo con informazione al titolare ove consentito; segnala istruzioni ritenute contrarie alla normativa. Limita accessi a personale autorizzato e vincolato a riservatezza; adotta misure art. 32 documentate. Non nomina sub-responsabili senza autorizzazione scritta specifica o generale con preavviso e possibilità di opposizione; impone obblighi equivalenti e resta responsabile verso il titolare. Assiste con richieste degli interessati, sicurezza, incidenti, DPIA e consultazioni; segnala violazioni senza ritardo mediante [canale]. Alla cessazione restituisce o cancella i dati a scelta del titolare e cancella copie salvo obblighi legali; concordare esportazione e cancellazione backup. Fornisce informazioni e consente audit/ispezioni, collaborando con il titolare. Allegati: istruzioni, misure verificate, elenco sub-responsabili e paesi, contatti, tempi di assistenza e modalità di fine servizio. Firma/approvazione delle parti [___]. Bozza da completare e validare, anche rispetto al contratto commerciale.

## 9. Approvazione e fonti

Titolare [___] · referente tecnico [___] · consulente [___] · data [___] · prossima revisione [___]. Nessuna approvazione si presume.

Fonti normative e orientamento: Regolamento UE 2016/679, artt. 5, 6, 12–22, 24–25, 28, 30, 32–36 e 44 ss. (https://eur-lex.europa.eu/eli/reg/2016/679/oj/?locale=it); Garante, registro (https://www.garanteprivacy.it/registro-delle-attivita-di-trattamento), data breach (https://www.garanteprivacy.it/data-breach), DPIA (https://www.garanteprivacy.it/valutazione-d-impatto-della-protezione-dei-dati-dpia-). Consultate per la predisposizione del fascicolo; validare anche obblighi nazionali e settoriali.
