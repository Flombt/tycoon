"""Sert le jeu sur http://localhost:8137 pour le tester sur un téléphone ou dans un navigateur strict.

Le serveur de base de Python refuse les connexions simultanées au-delà de cinq ; le jeu charge plus de fichiers.
Usage : python3 tools/serve.py [port] [--reseau]
"""
import functools
import http.server
import pathlib
import sys


class Page(http.server.SimpleHTTPRequestHandler):
    def end_headers(self):
        self.send_header("Cache-Control", "no-store")
        super().end_headers()

    def log_message(self, *args):
        pass


class Serveur(http.server.ThreadingHTTPServer):
    request_queue_size = 128


racine = pathlib.Path(__file__).resolve().parent.parent
ports = [a for a in sys.argv[1:] if a.isdigit()]
port = int(ports[0]) if ports else 8137
hote = "0.0.0.0" if "--reseau" in sys.argv else "127.0.0.1"
print(f"http://localhost:{port}", flush=True)
Serveur((hote, port), functools.partial(Page, directory=str(racine))).serve_forever()
