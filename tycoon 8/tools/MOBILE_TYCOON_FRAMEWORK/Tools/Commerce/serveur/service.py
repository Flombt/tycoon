"""WSGI entry point. Production uses a private, persistent SQLite volume and an HTTPS proxy."""
import hashlib
import hmac
import json
import os
import re
import sqlite3
import time
from contextlib import closing
from urllib.parse import quote

PACKS = frozenset(("gems_25", "gems_100", "gems_300"))
SCOPE = "https://www.googleapis.com/auth/androidpublisher"


class Invalid(Exception):
    pass


def digest(value):
    return hashlib.sha256(value.encode("utf-8")).hexdigest()


def google_play(package, token):
    import google.auth
    from google.auth.transport.requests import AuthorizedSession
    credentials, _ = google.auth.default(scopes=[SCOPE])
    host = "https://androidpublisher.googleapis.com/androidpublisher/v3/applications/"
    url = host + quote(package, safe="") + "/purchases/productsv2/tokens/" + quote(token, safe="")
    with AuthorizedSession(credentials) as session:
        response = session.get(url, timeout=(3, 7), allow_redirects=False)
        if response.status_code in (400, 404, 410):
            raise Invalid()
        response.raise_for_status()
        return response.json()


def valid(receipt, player, product, sandbox):
    if not isinstance(receipt, dict) or receipt.get("purchaseStateContext", {}).get("purchaseState") != "PURCHASED":
        return False
    if not hmac.compare_digest(receipt.get("obfuscatedExternalAccountId", ""), player):
        return False
    if ("testPurchaseContext" in receipt) != sandbox:
        return False
    lines = receipt.get("productLineItem", [])
    if len(lines) != 1 or lines[0].get("productId") != product:
        return False
    details = lines[0].get("productOfferDetails", {})
    return (details.get("quantity") == 1 and details.get("refundableQuantity") == 1
            and details.get("consumptionState") == "CONSUMPTION_STATE_YET_TO_BE_CONSUMED")


def create(package, path, *, sandbox=False, fetch=google_play):
    if not re.fullmatch(r"[a-zA-Z][a-zA-Z0-9_]*(\.[a-zA-Z][a-zA-Z0-9_]*)+", package):
        raise ValueError("Identifiant de jeu non valide")
    if not os.path.isabs(path):
        raise ValueError("Indiquer le chemin absolu du registre persistant")
    # On a brand new file SQLite can return BUSY immediately when another worker enables WAL.
    # Retry that transient condition only. Configuration, access and disk errors propagate.
    limit = time.monotonic() + 5.0
    while True:
        try:
            with closing(sqlite3.connect(path, timeout=0.25)) as db:
                db.execute("PRAGMA journal_mode=WAL")
                db.execute("""CREATE TABLE IF NOT EXISTS grants (
                    grant_id TEXT PRIMARY KEY, game TEXT NOT NULL, sandbox INTEGER NOT NULL,
                    player TEXT NOT NULL, product TEXT NOT NULL, created INTEGER NOT NULL, fulfilled INTEGER)""")
            break
        except sqlite3.OperationalError as error:
            code = getattr(error, "sqlite_errorcode", None)
            locked = code is not None and (code & 255) in (sqlite3.SQLITE_BUSY, sqlite3.SQLITE_LOCKED)
            if code is None:
                locked = "locked" in str(error).lower()
            if not locked or time.monotonic() >= limit:
                raise
            time.sleep(.05)

    def transact(route, account, product, token):
        if product not in PACKS or not isinstance(token, str) or not 1 <= len(token) <= 4096:
            raise Invalid()
        key, player = digest(token), digest(account)
        # Recheck with Play even after a timeout. No grant can be issued against an old cached answer.
        if route == "/verify" and not valid(fetch(package, token), player, product, sandbox):
            raise Invalid()
        with closing(sqlite3.connect(path, timeout=5)) as db:
            db.execute("PRAGMA synchronous=FULL")
            with db:
                db.execute("BEGIN IMMEDIATE")
                if route == "/verify":
                    db.execute("INSERT OR IGNORE INTO grants VALUES(?,?,?,?,?,?,NULL)",
                               (key, package, sandbox, player, product, int(time.time())))
                row = db.execute("SELECT game,sandbox,player,product,fulfilled FROM grants WHERE grant_id=?", (key,)).fetchone()
                if not row or row[:4] != (package, sandbox, player, product):
                    raise Invalid()
                done = row[4] is not None
                if route == "/complete" and not done:
                    db.execute("UPDATE grants SET fulfilled=? WHERE grant_id=? AND fulfilled IS NULL", (int(time.time()), key))
                    done = True
        return dict(product=product, grant=key, delivered=done)

    def app(env, start_response):
        def answer(status, value=None):
            data = json.dumps(value or {}, separators=(",", ":")).encode()
            start_response(status, [("Content-Type","application/json"), ("Cache-Control","no-store"), ("Content-Length",str(len(data)))])
            return [data]

        route = env.get("PATH_INFO")
        if route not in ("/verify", "/complete") or env.get("REQUEST_METHOD") != "POST":
            return answer("404 Not Found")
        if env.get("CONTENT_TYPE", "").partition(";")[0] != "application/json":
            return answer("415 Unsupported Media Type")
        auth = re.fullmatch("Bearer ([a-f0-9]{64})", env.get("HTTP_AUTHORIZATION", ""))
        if not auth:
            return answer("401 Unauthorized")
        try:
            n = int(env.get("CONTENT_LENGTH") or "0")
            if not 0 < n <= 8192:
                return answer("413 Content Too Large")
            payload = json.loads(env["wsgi.input"].read(n))
            if not isinstance(payload, dict) or set(payload) != {"product", "token"} or not isinstance(payload["product"],str):
                raise Invalid()
            return answer("200 OK", transact(route, auth[1], payload["product"], payload["token"]))
        except (Invalid, ValueError, UnicodeError, RecursionError):
            return answer("400 Bad Request")
        except Exception:
            # No request body or Google URL in logs or in client-facing exceptions.
            return answer("503 Service Unavailable")
    return app


def configured():
    mode = os.environ["PLAY_MODE"]
    if mode not in ("live","sandbox"):
        raise ValueError("PLAY_MODE doit être live ou sandbox")
    return create(os.environ["PLAY_PACKAGE"], os.environ["PLAY_LEDGER"], sandbox=mode=="sandbox")
