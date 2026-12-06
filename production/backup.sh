#!/usr/bin/env bash
set -euo pipefail
umask 077
# Configurare GDR_ROOT, GDR_DOMAIN, GDR_BACKUP_ROOT, GDR_STAGING_ROOT e GDR_AGE_RECIPIENT nell'ambiente del servizio root.
: "${GDR_ROOT:?}" "${GDR_DOMAIN:?}" "${GDR_BACKUP_ROOT:?}" "${GDR_STAGING_ROOT:?}" "${GDR_AGE_RECIPIENT:?}"
[[ "$EUID" == 0 && "$GDR_AGE_RECIPIENT" == age1* ]] || exit 1
[[ "${GDR_ENCRYPTED_STAGING_CONFIRMED:-}" == yes ]] || { echo 'Staging cifrato da verificare prima del backup'; exit 1; }
for cmd in docker age tar flock; do command -v "$cmd" >/dev/null; done
cd "$(dirname "${BASH_SOURCE[0]}")"
[[ -d "$GDR_BACKUP_ROOT" && -d "$GDR_STAGING_ROOT" && -d "$GDR_ROOT/storage" && -d "$GDR_ROOT/dp" && -f "$GDR_ROOT/vault/vault-v1.key" ]] || exit 1
exec 9>"$GDR_STAGING_ROOT/.backup.lock"; flock -n 9
compose=(docker compose -f compose.yml)
# Eseguire in finestra di manutenzione; nessun altro writer, migrazione o bootstrap deve essere attivo.
[[ -z $("${compose[@]}" --profile maintenance ps --status running -q migrate bootstrap) ]] || exit 1
was_running=$("${compose[@]}" ps --status running -q app)
work=$(mktemp -d "$GDR_STAGING_ROOT/gdr.XXXXXXXX")
stamp=$(date -u +%Y%m%dT%H%M%SZ)-${work##*.}
archive="$GDR_BACKUP_ROOT/gdr-$stamp.tar.age"
keycopy="$GDR_BACKUP_ROOT/gdr-key-$stamp.tar.age"
cleanup(){ rc=$?; trap - EXIT; rm -rf -- "$work"; rm -f -- "$archive.part" "$keycopy.part"; if [[ -n "$was_running" ]]; then "${compose[@]}" start app || rc=1; fi; exit "$rc"; }
trap cleanup EXIT
"${compose[@]}" stop app
"${compose[@]}" exec -T db pg_dump -U postgres -d gdrfirearms -Fc > "$work/database.dump"
[[ -s "$work/database.dump" ]]
tar -C "$work" -cf - database.dump -C "$GDR_ROOT" storage dp | age -r "$GDR_AGE_RECIPIENT" -o "$archive.part"
tar -C "$GDR_ROOT" -cf - vault config/app config/migration config/db | age -r "$GDR_AGE_RECIPIENT" -o "$keycopy.part"
[[ -s "$archive.part" && -s "$keycopy.part" ]]
mv -- "$keycopy.part" "$keycopy"; mv -- "$archive.part" "$archive"
printf 'Backup cifrati creati: %s e %s. Copiare separatamente offsite e verificare restore.\n' "$archive" "$keycopy"
