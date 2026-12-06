# GDRFirearms — produzione Docker (release candidate)

**Non eseguire sul PC di sviluppo.** Configurazione candidata per VPS Linux Ubuntu con Docker Engine/Compose v2, dominio pubblico, volume cifrato e accesso amministrativo SSH. Il compose di sviluppo rimane invariato. Prima di dati reali: staging separato, validazione immagini, test di ripristino, firewall e accordi privacy. Dimensionare RAM e disco anche per ClamAV (diversi GB di RAM complessivi); misurare su staging.

## Architettura

Caddy gestisce TLS automatico per dominio reale; soltanto porte 80/443 TCP e 443 UDP pubblicate. ASP.NET Core su 8080 interno, utente 1654, root filesystem in sola lettura. PostgreSQL 17 e ClamAV senza porte host. Backend interno e rete separata per aggiornamento firme antivirus; proxy fidato IP 172.30.42.2 (verificare assenza conflitti subnet). DB: ruolo runtime senza superuser/DDL; migrazioni esplicite con ruolo dedicato. Usare volumi persistenti cifrati per database, storage, key ring, chiave vault, certificati e staging. Configurazione sensibile in file montati in sola lettura, fuori Git e immagine. Le chiavi Data Protection sono persistenti ma protette a riposo dal volume/ACL, non da un certificato aggiuntivo; valutare protezione certificato/KMS in base al rischio. Non copiare le chiavi DPAPI Windows alla cieca: per trasferire dati esistenti, verificare portabilità audit e cookie e piano di migrazione con stessa protezione; cambiare application name può rendere indecifrabili gli snapshot storici. Non riusare chiavi sviluppo in nuova installazione.

## Prima installazione (database nuovo)

1. Installare Docker/Compose e aggiornamenti OS. Predisporre disco/volume cifrato e recovery sicuro; verificare anche Docker root, swap, snapshot provider. Proteggere accesso SSH con chiavi e verificare seconda sessione prima di disabilitare password/root. Consentire dal firewall provider 80/443 e SSH solo da IP/VPN autorizzato; non esporre 5432, 5434, 3310, 8080. Docker published ports possono aggirare regole UFW. Valutare accesso gestionale via VPN/allowlist. Non modificare regole da remoto senza console di recupero.
2. Clonare il repository revisionato in `/opt/gdrfirearms`, verificare i permessi e che sia privato. Configurare DNS A/AAAA (solo IPv6 se effettivamente funzionante). Scegliere dominio e directory cifrata **nuova**. Dalla root del repo eseguire come amministratore host `sudo bash production/init-host.sh /srv/gdrfirearms`. NON eseguire su dati esistenti; non rigenerare chiavi. Il comando chiede email/password bootstrap e genera segreti casuali. Conservare subito copia cifrata offline della chiave vault e configurazione; approvare permessi e owner. Se init fallisce a metà, esaminare la directory invece di cancellarla automaticamente. Non esporre il servizio prima di bootstrap e collaudo.
3. `cp production/.env.example production/.env`; modificare GDR_DOMAIN e GDR_ROOT. Il file contiene solo parametri non segreti. Eseguire dalla root del repo:

```bash
# Nessun segreto stampato nella configurazione Compose
sudo docker compose --env-file production/.env -f production/compose.yml --profile maintenance config --quiet
sudo docker compose --env-file production/.env -f production/compose.yml build app
sudo docker compose --env-file production/.env -f production/compose.yml up -d --wait db clamav
sudo docker compose --env-file production/.env -f production/compose.yml run --rm --no-deps migrate
sudo docker compose --env-file production/.env -f production/compose.yml run --rm --no-deps bootstrap
```

Verificare exit code di ogni comando prima del successivo. `migrate` applica le migrazioni EF già presenti e non va eseguito contemporaneamente all'app. Se database esistente, fare backup verificato e procedura dedicata; il file init-db.sh viene eseguito soltanto su cluster nuovo. In staging verificare che gdr_app non possa CREATE TABLE o ALTER SCHEMA e che possa eseguire le operazioni richieste; eventuali estensioni/migrazioni privilegiate vanno valutate separatamente. Dopo bootstrap rimuovere **solo** `Admin__Password` e `Admin__Email` dalla directory bootstrap; non toccare altri segreti. Identity non riceve password admin a runtime ordinario. Verificare che il primo accesso richieda configurazione MFA.

```bash
sudo docker compose --env-file production/.env -f production/compose.yml up -d app proxy
sudo docker compose --env-file production/.env -f production/compose.yml ps
```

Verificare certificato HTTPS, cookie, host header, redirect, accesso anonimo, ruoli, upload validi e antivirus pronto (la prima scansione può richiedere download delle firme). Verificare i permessi di directory bind ClamAV e Caddy rispetto agli UID delle immagini effettive; non ricorrere a chmod 777. Testare la generazione PDF su Linux con font e QuestPDF. Controllare che il proxy sia l'unico ingresso e che l'app riconosca HTTPS. Verificare che il key ring e la cifratura rimangano disponibili dopo ricreazione container. Le immagini hanno tag di famiglia, non digest immutabili: approvare versioni/digest e aggiornamenti con test prima del rilascio. Il servizio non è ancora collaudato sul VPS.

## Backup Linux automatici

`backup.sh` ferma e riavvia l'app durante una finestra di manutenzione (sito momentaneamente indisponibile), crea un dump e cifra archivio e copia separata chiavi/config con age. Richiede staging cifrato, Docker e age; non lascia la chiave privata age sul server. Deve esserci un solo writer, nessuna migrazione/console in corso. Root e Docker admin sono privilegiati: proteggere l'host. Non inserire chiavi private nei file env. Generare chiave age su supporto separato/offline, conservare due copie e usare sul server solo destinatario `age1...`. Configurare `/etc/gdrfirearms/backup.env` (root 0600) con:

```text
GDR_ROOT=/srv/gdrfirearms
GDR_DOMAIN=DOMINIO_REALE
GDR_BACKUP_ROOT=/percorso/backup-cifrati
GDR_STAGING_ROOT=/percorso/staging-cifrato
GDR_AGE_RECIPIENT=age1...CHIAVE_PUBBLICA
GDR_ENCRYPTED_STAGING_CONFIRMED=yes
```

Creare directory root 0700, verificare volume e capacità. Il valore di conferma non misura la cifratura: è una dichiarazione esplicita dell'amministratore. Eseguire manualmente tramite systemd dopo aver copiato `gdr-backup.service` e `.timer` in `/etc/systemd/system`, adattando i percorsi `/opt/gdrfirearms` se necessario. `systemctl daemon-reload`; `systemctl start gdr-backup.service`; controllare esito e journal. Copiare entrambi gli archivi offsite, preferibilmente separati, verificare decifratura offline e ripristino su sistema isolato. Poi `systemctl enable --now gdr-backup.timer`. Monitorare fallimenti e data ultimo backup/restore. Non cancellare backup automaticamente: definire retention, RPO/RTO e offsite con titolare. Backup non include certificati Caddy (riemissione o backup separato), codice (Git), configurazione provider/OS o chiave privata age; documentare e proteggere separatamente.

## Ripristino e aggiornamento

Non ripristinare sopra produzione. Preparare nuovo cluster/host isolato con versioni compatibili; ricostruire ruoli/ownership e autorizzazioni, ripristinare dump PostgreSQL con `pg_restore` verificando errori, storage e key ring dalla stessa copia, chiave vault/config dalla copia separata corrispondente; proteggere i temporanei. Non creare una nuova chiave se i dati sono già cifrati. Verificare `--gdr-vault=verify`, login, MFA, audit decifrabile, PDF, allegati e autorizzazioni. Una volta verificato, pianificare cutover. Migrazione Windows → Linux richiede piano separato per Data Protection e dati esistenti. Se si spostano dati personali, usare canali cifrati e non repository o chat. Per aggiornamenti: backup testato, stop app, nuova immagine, migrazioni esplicite, avvio e smoke test. Rollback schema non automatico: usare restore coerente solo su decisione autorizzata. Mai `docker compose down -v` su dati reali.

## Controlli

Il comando di emergenza MFA resta console-only: avviare app fermata con `docker compose --env-file production/.env -f production/compose.yml run --rm --no-deps app --mfa-emergency-recovery=true` in TTY privata, non pubblicare l'output. Verificare codice monouso, audit e ripristino prima di uso reale. La policy di autorizzazione può essere controllata con `--gdr-check-auth=true` su staging. La configurazione non è una certificazione GDPR e non sostituisce test di sicurezza, backup verificato e valutazione dei rischi.

Riferimenti tecnici: https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0 ; https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0 ; https://docs.docker.com/compose/ ; https://github.com/FiloSottile/age .
