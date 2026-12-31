"""Compare la table de mixage C# à WebAudio (Chrome) : écart en dB sous le signal, au total et par famille de sons."""
import array, base64, math, os, subprocess, sys
here = os.path.dirname(os.path.abspath(__file__)); os.chdir(here); sys.path.insert(0, here)
from chrome import Chrome
c = Chrome(); c.open(); js = open('mix.js', encoding='utf8').read(); bad = 0
env = dict(os.environ, DOTNET_ROOT=os.path.expanduser('~/.dotnet'))
for parts in ('keys', 'sounds', 'tones', 'hush', 'keys,sounds,tones,hush'):
    c.open(); web = array.array('f', base64.b64decode(c.run(f'globalThis.PARTS={parts!r};' + js)))
    raw = subprocess.run([env['DOTNET_ROOT'] + '/dotnet', '../obj/Tests/bin/net10.0/Tests.dll', 'mix', parts], env=env, stdout=subprocess.PIPE, check=True).stdout; cs = array.array('f', raw)
    n = min(len(web), len(cs)); sig = math.sqrt(sum(x * x for x in web) / n); err = math.sqrt(sum((a - b) ** 2 for a, b in zip(web, cs)) / n)
    db = 20 * math.log10(max(err, 1e-9) / sig); print(f'{parts:26} niveau {sig:.4f} / {math.sqrt(sum(x*x for x in cs)/n):.4f}  crête {max(map(abs, web)):.3f} / {max(map(abs, cs)):.3f}  écart {db:6.1f} dB'); bad += db > -30
c.close(); sys.exit(bool(bad))
