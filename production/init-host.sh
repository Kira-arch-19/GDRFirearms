#!/usr/bin/env bash
set -euo pipefail
umask 077
if [[ $EUID -ne 0 ]]; then echo 'Eseguire come root sul VPS di staging/produzione, non sul PC.' >&2; exit 1; fi
root=${1:?Indicare percorso assoluto su volume cifrato, es. /srv/gdrfirearms}
[[ "$root" == /* && "$root" != / && "$root" != /srv && "$root" != /var ]] || exit 1
if [[ -e "$root" ]]; then echo 'Percorso gia esistente: non rigenerare chiavi o credenziali.' >&2; exit 1; fi
command -v openssl >/dev/null
read -r -p 'Confermare volume cifrato, backup delle chiavi e installazione NUOVA (NUOVO): ' ok
[[ "$ok" == NUOVO ]] || exit 1
read -r -p 'Email admin iniziale: ' email
[[ "$email" == *@* && "$email" != *[[:space:]]* ]] || exit 1
read -r -s -p 'Password admin iniziale (almeno 12 caratteri, maiuscole, minuscole, cifra e simbolo): ' admin; echo
[[ ${#admin} -ge 12 && "$admin" =~ [[:upper:]] && "$admin" =~ [[:lower:]] && "$admin" =~ [[:digit:]] && "$admin" =~ [^[:alnum:]] ]] || exit 1
install -d -m 0700 "$root"
for d in storage dp vault config/app config/migration config/bootstrap; do install -d -m 0700 -o 1654 -g 1654 "$root/$d"; done
for d in db clamav caddy-data caddy-config; do install -d -m 0700 "$root/$d"; done
install -d -m 0755 "$root/config/db"
app=$(openssl rand -hex 32); mig=$(openssl rand -hex 32); pg=$(openssl rand -hex 32)
printf %s "$app" > "$root/config/db/app-password"
printf %s "$mig" > "$root/config/db/migration-password"
printf %s "$pg" > "$root/config/db/postgres-password"
chmod 0444 "$root/config/db/"*-password
printf 'Host=db;Port=5432;Database=gdrfirearms;Username=gdr_app;Password=%s;Include Error Detail=false' "$app" > "$root/config/app/ConnectionStrings__DefaultConnection"
printf 'Host=db;Port=5432;Database=gdrfirearms;Username=gdr_migrator;Password=%s;Include Error Detail=false' "$mig" > "$root/config/migration/ConnectionStrings__DefaultConnection"
cp "$root/config/app/ConnectionStrings__DefaultConnection" "$root/config/bootstrap/ConnectionStrings__DefaultConnection"
printf %s "$email" > "$root/config/bootstrap/Admin__Email"
printf %s "$admin" > "$root/config/bootstrap/Admin__Password"
openssl rand -out "$root/vault/vault-v1.key" 32
for d in app migration bootstrap; do chown -R 1654:1654 "$root/config/$d"; chmod 0400 "$root/config/$d/"*; done
chown 1654:1654 "$root/vault/vault-v1.key"; chmod 0400 "$root/vault/vault-v1.key"
unset app mig pg admin email
printf '%s\n' 'Creati segreti e directory per installazione nuova. Copiare chiave vault e configurazione in backup cifrato separato. Non riutilizzare chiavi di sviluppo.'
