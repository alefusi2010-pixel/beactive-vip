#!/usr/bin/env bash
# Prepara la VPS OVH per l'anteprima www.beactive.vip. Da lanciare come root (o con sudo) UNA volta.
# Crea: utente di deploy dedicato, cartella /var/www/BeactiveVIP, file password.
# Non tocca file, utenti o vhost di "tariffe".
set -euo pipefail

DEPLOY_USER=beactivevip
SITE_DIR=/var/www/BeactiveVIP

if command -v nginx >/dev/null; then WEB=nginx; HTPASS=/etc/nginx/BeactiveVIP.htpasswd; WEBUSER=www-data
elif command -v apache2 >/dev/null; then WEB=apache; HTPASS=/etc/apache2/BeactiveVIP.htpasswd; WEBUSER=www-data
else echo "Nessun nginx/apache trovato: installane uno prima (apt install nginx)"; exit 1; fi
echo "Web server rilevato: $WEB"

# 1. Utente dedicato al deploy, senza sudo, con accesso solo via chiave SSH
id "$DEPLOY_USER" >/dev/null 2>&1 || adduser --disabled-password --gecos "" "$DEPLOY_USER"
install -d -m 700 -o "$DEPLOY_USER" -g "$DEPLOY_USER" /home/$DEPLOY_USER/.ssh
touch /home/$DEPLOY_USER/.ssh/authorized_keys
chown "$DEPLOY_USER:$DEPLOY_USER" /home/$DEPLOY_USER/.ssh/authorized_keys
chmod 600 /home/$DEPLOY_USER/.ssh/authorized_keys

# 2. Cartella del sito: scrivibile solo dall'utente di deploy, leggibile dal web server
install -d -m 755 -o "$DEPLOY_USER" -g "$WEBUSER" "$SITE_DIR"

# 3. Password dell'anteprima
command -v htpasswd >/dev/null || apt-get install -y apache2-utils
if [ ! -f "$HTPASS" ]; then
  echo "Scegli la password per l'utente 'anteprima':"
  htpasswd -c "$HTPASS" anteprima
  chown root:"$WEBUSER" "$HTPASS"; chmod 640 "$HTPASS"
fi

# 4. rsync serve al deploy da GitHub
command -v rsync >/dev/null || apt-get install -y rsync

echo
echo "Fatto. Ora:"
echo " - incolla la chiave PUBBLICA di deploy in /home/$DEPLOY_USER/.ssh/authorized_keys"
echo " - copia deploy/${WEB}-beactive.vip.conf nella configurazione del web server e attivalo"
echo " - lancia certbot per beactive.vip e www.beactive.vip"
