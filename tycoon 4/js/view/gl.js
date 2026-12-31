// Petit moteur WebGL2 : trois formes instanciées à arêtes arrondies, ombre portée, halo lumineux.
(function (T) {
  'use strict';
  const STRIDE = 18;

  // ---- couleurs (hex sRGB → linéaire), avec cache ----
  const cache = {};
  const lin = v => v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4;
  T.rgb = hex => cache[hex] || (cache[hex] = [1, 3, 5].map(i => lin(parseInt(hex.slice(i, i + 2), 16) / 255)));
  T.hue = function (h) {
    h = ((h % 1) + 1) % 1 * 6;
    const f = v => { v = Math.abs(((h + v) % 6) - 3) - 1; return v < 0 ? 0.02 : v > 1 ? 1 : v * v * 0.98 + 0.02; };
    return [f(0), f(4), f(2)];
  };
  T.mix = (a, b, t) => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t];
  const WHITE = [1, 1, 1];

  // ---- quaternions ----
  const qMul = (a, b) => [a[3] * b[0] + a[0] * b[3] + a[1] * b[2] - a[2] * b[1], a[3] * b[1] - a[0] * b[2] + a[1] * b[3] + a[2] * b[0], a[3] * b[2] + a[0] * b[1] - a[1] * b[0] + a[2] * b[3], a[3] * b[3] - a[0] * b[0] - a[1] * b[1] - a[2] * b[2]];
  T.qAxis = (x, y, z, a) => { const s = Math.sin(a / 2); return [x * s, y * s, z * s, Math.cos(a / 2)]; };
  T.qMul = qMul;

  // ---- liste d'instances avec pile de repères ----
  T.Scene = class {
    constructor(cap = 9000) {
      this.sets = [0, 1, 2].map(() => ({ data: new Float32Array(cap * STRIDE), n: 0 }));   // 0 boîte fine, 1 boîte légère, 2 cylindre
      this.stack = [];
      this.clear();
    }
    clear() { for (const s of this.sets) s.n = 0; this.p = [0, 0, 0]; this.q = [0, 0, 0, 1]; this.k = 1; this.stack.length = 0; }
    push(x, y, z, yaw = 0, scale = 1) {
      this.stack.push(this.p, this.q, this.k);
      this.p = this.spot(x, y, z);
      if (yaw) this.q = qMul(this.q, [0, Math.sin(yaw / 2), 0, Math.cos(yaw / 2)]);
      this.k *= scale;
    }
    turn(q) { this.stack.push(this.p, this.q, this.k); this.q = qMul(this.q, q); }
    pop() { this.k = this.stack.pop(); this.q = this.stack.pop(); this.p = this.stack.pop(); }
    spot(x, y, z) {
      const q = this.q, k = this.k; x *= k; y *= k; z *= k;
      const a = 2 * (q[1] * z - q[2] * y), b = 2 * (q[2] * x - q[0] * z), c = 2 * (q[0] * y - q[1] * x);
      return [this.p[0] + x + q[3] * a + q[1] * c - q[2] * b, this.p[1] + y + q[3] * b + q[2] * a - q[0] * c, this.p[2] + z + q[3] * c + q[0] * b - q[1] * a];
    }
    // x,y,z : centre · w,h,d : dimensions · r : arrondi · e : lumière propre · taper : resserrement du haut · glyph : lettre · gloss
    put(set, x, y, z, w, h, d, col, r = 0.06, e = 0, taper = 1, glyph = -1, gloss = 0.35, local = null) {
      let s = this.sets[set];
      if ((s.n + 1) * STRIDE > s.data.length) { const big = new Float32Array(s.data.length * 2); big.set(s.data); s.data = big; }
      const p = this.spot(x, y, z), q = local ? qMul(this.q, local) : this.q, k = this.k, o = s.n++ * STRIDE, D = s.data;
      D[o] = p[0]; D[o + 1] = p[1]; D[o + 2] = p[2];
      D[o + 3] = w * k / 2; D[o + 4] = h * k / 2; D[o + 5] = d * k / 2;
      D[o + 6] = q[0]; D[o + 7] = q[1]; D[o + 8] = q[2]; D[o + 9] = q[3];
      D[o + 10] = col[0]; D[o + 11] = col[1]; D[o + 12] = col[2]; D[o + 13] = e;
      D[o + 14] = r * k; D[o + 15] = taper; D[o + 16] = glyph; D[o + 17] = gloss;
    }
    box(x, y, z, w, h, d, col, r, e, taper, glyph, gloss, local) { this.put(0, x, y, z, w, h, d, col, r, e, taper, glyph, gloss, local); }
    bit(x, y, z, w, h, d, col, r, e, taper, glyph, gloss, local) { this.put(1, x, y, z, w, h, d, col, r, e, taper, glyph, gloss, local); }
    can(x, y, z, w, h, d, col, r, e, taper, glyph, gloss, local) { this.put(2, x, y, z, w, h, d, col, r, e, taper, glyph, gloss, local); }
  };

  // Un sommet = coin (±1) + normale : l'arrondi garde la même taille quelle que soit l'échelle.
  function boxMesh(k) {
    const out = [], n = 2 * k + 2;
    const grid = i => i <= k ? [-1, Math.tan(-(1 - i / k) * Math.PI / 4)] : [1, Math.tan((i - k - 1) / k * Math.PI / 4)];
    for (let axis = 0; axis < 3; axis++) for (const side of [-1, 1]) {
      const v = (i, j) => { const [su, tu] = grid(i), [sv, tv] = grid(j), c = [0, 0, 0], m = [0, 0, 0], a1 = (axis + 1) % 3, a2 = (axis + 2) % 3, l = Math.hypot(1, tu, tv); c[axis] = side; c[a1] = su; c[a2] = sv; m[axis] = side / l; m[a1] = tu / l; m[a2] = tv / l; return [...c, ...m]; };
      for (let i = 0; i < n - 1; i++) for (let j = 0; j < n - 1; j++) {
        const a = v(i, j), b = v(i + 1, j), c = v(i + 1, j + 1), d = v(i, j + 1);
        side > 0 ? out.push(...a, ...b, ...c, ...a, ...c, ...d) : out.push(...a, ...c, ...b, ...a, ...d, ...c);
      }
    }
    return new Float32Array(out);
  }
  function canMesh(seg, k) {
    const rings = [[0, -1, 0, -1]];                                             // rayon, y, normale radiale, normale y
    for (let i = 0; i <= k; i++) { const a = i / k * Math.PI / 2; rings.push([1, -1, Math.sin(a), -Math.cos(a)]); }
    for (let i = 0; i <= k; i++) { const a = i / k * Math.PI / 2; rings.push([1, 1, Math.cos(a), Math.sin(a)]); }
    rings.push([0, 1, 0, 1]);
    const out = [], v = (r, s) => { const a = s / seg * Math.PI * 2, c = Math.cos(a), z = Math.sin(a), g = rings[r]; return [c * g[0], g[1], z * g[0], c * g[2], g[3], z * g[2]]; };
    for (let r = 0; r < rings.length - 1; r++) for (let s = 0; s < seg; s++) { const a = v(r, s), b = v(r, s + 1), c = v(r + 1, s + 1), d = v(r + 1, s); out.push(...a, ...c, ...b, ...a, ...d, ...c); }
    return new Float32Array(out);
  }

  const VS = `#version 300 es
precision highp float;
layout(location=0) in vec3 aCorner; layout(location=1) in vec3 aNormal;
layout(location=2) in vec3 iPos; layout(location=3) in vec3 iHalf; layout(location=4) in vec4 iQuat; layout(location=5) in vec4 iColor; layout(location=6) in vec4 iMisc;
uniform mat4 uView, uLight; uniform bool uShadowPass;
out vec3 vN, vP; out vec4 vL, vColor; out vec3 vGlyph; flat out vec2 vMisc;
vec3 spin(vec4 q, vec3 v){ return v + 2.*cross(q.xyz, cross(q.xyz, v) + q.w*v); }
void main(){
  float r = min(iMisc.x, min(iHalf.x, min(iHalf.y, iHalf.z)));
  vec3 p = aCorner*(iHalf - r) + aNormal*r, n = aNormal;
  float up = clamp(p.y/iHalf.y*.5 + .5, 0., 1.);
  float t = mix(1., iMisc.y, up);
  vec2 flatUv = p.xz/iHalf.xz;
  p.xz *= t;
  n = normalize(vec3(n.x, n.y + length(n.xz)*(1. - iMisc.y)*iHalf.x/(2.*iHalf.y), n.z));
  vec3 w = iPos + spin(iQuat, p);
  vN = spin(iQuat, n); vP = w; vColor = iColor; vMisc = vec2(iMisc.z, iMisc.w);
  vGlyph = vec3(flatUv.x*iHalf.x, flatUv.y*iHalf.z, aNormal.y) / vec3(min(iHalf.x, iHalf.z), min(iHalf.x, iHalf.z), 1.);
  vL = uLight*vec4(w, 1.);
  gl_Position = (uShadowPass ? uLight : uView)*vec4(w, 1.);
}`;
  const FS = `#version 300 es
precision highp float; precision highp sampler2DShadow;
in vec3 vN, vP; in vec4 vL, vColor; in vec3 vGlyph; flat in vec2 vMisc;
uniform sampler2DShadow uShadow; uniform sampler2D uGlyphs; uniform vec3 uSun, uEye, uSky, uGround; uniform float uTexel, uGlow;
out vec4 o;
float shade(vec3 n){
  vec3 c = vL.xyz*.5 + .5;
  if (c.x < 0. || c.x > 1. || c.y < 0. || c.y > 1. || c.z > 1.) return 1.;
  c.z -= .0016 + .003*(1. - max(dot(n, uSun), 0.));
  float s = 0.;
  for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) s += texture(uShadow, vec3(c.xy + vec2(x, y)*uTexel*1.4, c.z));
  return s/9.;
}
void main(){
  vec3 n = normalize(vN), alb = vColor.rgb; float e = vColor.a, ink = 0.;
  if (vMisc.x >= 0. && vGlyph.z > .5) {
    vec2 uv = vGlyph.xy*.62 + .5;
    if (uv.x > .02 && uv.x < .98 && uv.y > .02 && uv.y < .98) {
      float g = floor(vMisc.x + .5);
      ink = texture(uGlyphs, (vec2(mod(g, 8.), floor(g/8.)) + uv)/8.).r;
      float lum = dot(alb, vec3(.3, .6, .1));
      vec3 pen = lum > .28 ? alb*.13 : mix(vec3(1.), alb*3. + .5, .3);
      alb = mix(alb, pen, ink*.92);
    }
  }
  float d = max(dot(n, uSun), 0.), sh = d > 0. ? shade(n) : 0.;
  vec3 hemi = mix(uGround, uSky, n.y*.5 + .5);
  vec3 h = normalize(uSun + uEye);
  float gl = vMisc.y, sp = pow(max(dot(n, h), 0.), mix(12., 120., gl))*gl*sh;
  float rim = pow(1. - max(dot(n, uEye), 0.), 3.);
  vec3 c = alb*(hemi*.62 + vec3(1.06, 1., .9)*d*sh*.82) + sp*.55 + rim*uSky*.10;
  c = mix(c, vColor.rgb*(1.05 + .5*uGlow) + .05, clamp(e, 0., 1.)*(1. - ink*.8));
  c = c/(1. + max(max(c.r, max(c.g, c.b)) - .82, 0.)*.75);
  o = vec4(pow(clamp(c, 0., 1.), vec3(1./2.2)), clamp(e, 0., 1.));
}`;
  const QUAD = `#version 300 es
out vec2 uv; void main(){ uv = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2); gl_Position = vec4(uv*2. - 1., 0., 1.); }`;
  const BRIGHT = `#version 300 es
precision mediump float; in vec2 uv; uniform sampler2D uTex; out vec4 o; void main(){ vec4 c = texture(uTex, uv); o = vec4(c.rgb*c.a, 1.); }`;
  const BLUR = `#version 300 es
precision mediump float; in vec2 uv; uniform sampler2D uTex; uniform vec2 uDir; out vec4 o;
void main(){ vec3 c = texture(uTex, uv).rgb*.2; for (int i = 1; i < 6; i++) { float w = .16*exp(-float(i*i)/11.)*1.05; c += (texture(uTex, uv + uDir*float(i)*1.5).rgb + texture(uTex, uv - uDir*float(i)*1.5).rgb)*w; } o = vec4(c, 1.); }`;
  const FINAL = `#version 300 es
precision mediump float; in vec2 uv; uniform sampler2D uTex, uBloom; uniform float uGlow; out vec4 o;
void main(){ vec3 c = texture(uTex, uv).rgb, b = texture(uBloom, uv).rgb; c = 1. - (1. - c)*(1. - b*(.75 + .5*uGlow)); float v = distance(uv, vec2(.5)); c *= 1. - smoothstep(.45, .95, v)*.22; o = vec4(c, 1.); }`;

  T.Renderer = class {
    constructor(canvas) {
      this.canvas = canvas;
      const gl = this.gl = canvas.getContext('webgl2', { antialias: false, alpha: false, powerPreference: 'high-performance' });
      if (!gl) throw new Error('WebGL2 indisponible');
      this.main = this.program(VS, FS); this.bright = this.program(QUAD, BRIGHT); this.blur = this.program(QUAD, BLUR); this.final = this.program(QUAD, FINAL);
      this.meshes = [boxMesh(3), boxMesh(1), canMesh(24, 3)].map(d => this.mesh(d));
      this.size = 2048;
      this.shadowTex = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, this.shadowTex);
      gl.texStorage2D(gl.TEXTURE_2D, 1, gl.DEPTH_COMPONENT24, this.size, this.size);
      for (const [k, v] of [[gl.TEXTURE_MIN_FILTER, gl.LINEAR], [gl.TEXTURE_MAG_FILTER, gl.LINEAR], [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE], [gl.TEXTURE_COMPARE_MODE, gl.COMPARE_REF_TO_TEXTURE], [gl.TEXTURE_COMPARE_FUNC, gl.LEQUAL]]) gl.texParameteri(gl.TEXTURE_2D, k, v);
      this.shadowFb = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, this.shadowFb);
      gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.TEXTURE_2D, this.shadowTex, 0); gl.drawBuffers([gl.NONE]); gl.readBuffer(gl.NONE);
      this.empty = gl.createVertexArray();
      this.glyphTex = gl.createTexture();
      this.w = this.h = 0;
    }
    program(vs, fs) {
      const gl = this.gl, p = gl.createProgram();
      for (const [type, src] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) { const s = gl.createShader(type); gl.shaderSource(s, src); gl.compileShader(s); if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(s)); gl.attachShader(p, s); }
      gl.linkProgram(p); if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(p));
      const u = {}; for (let i = 0; i < gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS); i++) { const n = gl.getActiveUniform(p, i).name; u[n] = gl.getUniformLocation(p, n); }
      return { p, u };
    }
    mesh(data) {
      const gl = this.gl, vao = gl.createVertexArray(); gl.bindVertexArray(vao);
      gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, data, gl.STATIC_DRAW);
      gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 3, gl.FLOAT, false, 24, 0); gl.enableVertexAttribArray(1); gl.vertexAttribPointer(1, 3, gl.FLOAT, false, 24, 12);
      const inst = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, inst);
      let off = 0; [3, 3, 4, 4, 4].forEach((n, i) => { gl.enableVertexAttribArray(2 + i); gl.vertexAttribPointer(2 + i, n, gl.FLOAT, false, STRIDE * 4, off); gl.vertexAttribDivisor(2 + i, 1); off += n * 4; });
      gl.bindVertexArray(null);
      return { vao, inst, count: data.length / 6 };
    }
    // Lettres du clavier : une planche 8 × 8 dessinée au démarrage.
    glyphs(labels, font) {
      const S = 128, c = document.createElement('canvas'); c.width = c.height = S * 8;
      const x = c.getContext('2d'); x.fillStyle = '#000'; x.fillRect(0, 0, c.width, c.height); x.fillStyle = '#fff'; x.textAlign = 'center'; x.textBaseline = 'middle';
      x.strokeStyle = '#fff'; x.lineWidth = 9; x.lineJoin = x.lineCap = 'round';
      labels.forEach((t, i) => { if (t === '⌫') { const a = (i % 8 + 0.5) * S, b = (Math.floor(i / 8) + 0.52) * S; x.beginPath(); x.moveTo(a - 36, b); x.lineTo(a - 14, b - 23); x.lineTo(a + 34, b - 23); x.lineTo(a + 34, b + 23); x.lineTo(a - 14, b + 23); x.closePath(); x.moveTo(a + 1, b - 9); x.lineTo(a + 19, b + 9); x.moveTo(a + 19, b - 9); x.lineTo(a + 1, b + 9); x.stroke(); return; } const px = t.length > 3 ? 27 : t.length > 1 ? 36 : 62; x.font = '700 ' + px + 'px ' + font; x.fillText(t, (i % 8 + 0.5) * S, (Math.floor(i / 8) + 0.52) * S); });
      const gl = this.gl; gl.bindTexture(gl.TEXTURE_2D, this.glyphTex);
      gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, false); gl.texImage2D(gl.TEXTURE_2D, 0, gl.R8, gl.RED, gl.UNSIGNED_BYTE, c); gl.generateMipmap(gl.TEXTURE_2D);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR);
    }
    resize(w, h) {
      if (w === this.w && h === this.h) return;
      const gl = this.gl; this.w = w; this.h = h; this.canvas.width = w; this.canvas.height = h;
      for (const k of ['msFb', 'fb', 'b1', 'b2']) if (this[k]) gl.deleteFramebuffer(this[k]);
      for (const k of ['msC', 'msD']) if (this[k]) gl.deleteRenderbuffer(this[k]);
      for (const k of ['tex', 't1', 't2']) if (this[k]) gl.deleteTexture(this[k]);
      const target = (tw, th) => { const t = gl.createTexture(), f = gl.createFramebuffer(); gl.bindTexture(gl.TEXTURE_2D, t); gl.texStorage2D(gl.TEXTURE_2D, 1, gl.RGBA8, tw, th); for (const [k, v] of [[gl.TEXTURE_MIN_FILTER, gl.LINEAR], [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]]) gl.texParameteri(gl.TEXTURE_2D, k, v); gl.bindFramebuffer(gl.FRAMEBUFFER, f); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, t, 0); return [t, f]; };
      [this.tex, this.fb] = target(w, h);
      this.bw = Math.max(1, w >> 2); this.bh = Math.max(1, h >> 2);
      [this.t1, this.b1] = target(this.bw, this.bh); [this.t2, this.b2] = target(this.bw, this.bh);
      const ms = Math.min(4, gl.getParameter(gl.MAX_SAMPLES));
      this.msFb = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, this.msFb);
      this.msC = gl.createRenderbuffer(); gl.bindRenderbuffer(gl.RENDERBUFFER, this.msC); gl.renderbufferStorageMultisample(gl.RENDERBUFFER, ms, gl.RGBA8, w, h); gl.framebufferRenderbuffer(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.RENDERBUFFER, this.msC);
      this.msD = gl.createRenderbuffer(); gl.bindRenderbuffer(gl.RENDERBUFFER, this.msD); gl.renderbufferStorageMultisample(gl.RENDERBUFFER, ms, gl.DEPTH_COMPONENT24, w, h); gl.framebufferRenderbuffer(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.RENDERBUFFER, this.msD);
    }
    begin(world, glow) {
      const gl = this.gl; this.glow = glow; this.world = world;
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.msFb); gl.viewport(0, 0, this.w, this.h); gl.disable(gl.SCISSOR_TEST);
      const c = T.rgb(world.desk).map(v => v ** (1 / 2.2)); gl.clearColor(c[0], c[1], c[2], 0); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
    }
    // view : { x, y, w, h } en pixels, origine en haut à gauche
    draw(scene, cam, view) {
      const gl = this.gl, { p, u } = this.main;
      gl.useProgram(p);
      this.meshes.forEach((m, i) => { const s = scene.sets[i]; gl.bindBuffer(gl.ARRAY_BUFFER, m.inst); gl.bufferData(gl.ARRAY_BUFFER, s.data.subarray(0, s.n * STRIDE), gl.DYNAMIC_DRAW); });
      const all = () => this.meshes.forEach((m, i) => { const n = scene.sets[i].n; if (n) { gl.bindVertexArray(m.vao); gl.drawArraysInstanced(gl.TRIANGLES, 0, m.count, n); } });
      gl.uniformMatrix4fv(u.uView, false, cam.matrix); gl.uniformMatrix4fv(u.uLight, false, cam.light);
      gl.enable(gl.DEPTH_TEST); gl.enable(gl.CULL_FACE); gl.disable(gl.SCISSOR_TEST);
      gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, null);
      gl.uniform1i(u.uShadow, 0); gl.uniform1i(u.uGlyphs, 1);
      gl.uniform1i(u.uShadowPass, 1); gl.bindFramebuffer(gl.FRAMEBUFFER, this.shadowFb); gl.viewport(0, 0, this.size, this.size); gl.clear(gl.DEPTH_BUFFER_BIT); all();
      gl.uniform1i(u.uShadowPass, 0); gl.bindFramebuffer(gl.FRAMEBUFFER, this.msFb);
      const y = this.h - view.y - view.h; gl.viewport(view.x, y, view.w, view.h); gl.enable(gl.SCISSOR_TEST); gl.scissor(view.x, y, view.w, view.h); gl.clear(gl.DEPTH_BUFFER_BIT);
      gl.bindTexture(gl.TEXTURE_2D, this.shadowTex); gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, this.glyphTex); gl.activeTexture(gl.TEXTURE0);
      gl.uniform3fv(u.uSun, cam.sun); gl.uniform3fv(u.uEye, cam.eye); gl.uniform3fv(u.uSky, T.rgb(this.world.sky)); gl.uniform3fv(u.uGround, T.rgb(this.world.ground)); gl.uniform1f(u.uTexel, 1 / this.size); gl.uniform1f(u.uGlow, this.glow);
      all(); gl.disable(gl.SCISSOR_TEST);
    }
    finish() {
      const gl = this.gl, pass = (prog, fb, w, h, tex, set) => { gl.useProgram(prog.p); gl.bindFramebuffer(gl.FRAMEBUFFER, fb); gl.viewport(0, 0, w, h); gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, tex); gl.uniform1i(prog.u.uTex, 0); if (set) set(prog.u); gl.drawArrays(gl.TRIANGLES, 0, 3); };
      gl.bindFramebuffer(gl.READ_FRAMEBUFFER, this.msFb); gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, this.fb); gl.blitFramebuffer(0, 0, this.w, this.h, 0, 0, this.w, this.h, gl.COLOR_BUFFER_BIT, gl.NEAREST);
      gl.disable(gl.DEPTH_TEST); gl.disable(gl.CULL_FACE); gl.bindVertexArray(this.empty);
      pass(this.bright, this.b1, this.bw, this.bh, this.tex);
      for (let i = 1; i <= 2; i++) { pass(this.blur, this.b2, this.bw, this.bh, this.t1, u => gl.uniform2f(u.uDir, i / this.bw, 0)); pass(this.blur, this.b1, this.bw, this.bh, this.t2, u => gl.uniform2f(u.uDir, 0, i / this.bh)); }
      pass(this.final, null, this.w, this.h, this.tex, u => { gl.uniform1f(u.uGlow, this.glow); gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, this.t1); gl.uniform1i(u.uBloom, 1); gl.activeTexture(gl.TEXTURE0); });
    }
  };

  // ---- caméra orthographique oblique (comme TycoonCamera) ----
  T.Camera = class {
    constructor(yaw, pitch) { this.yaw = yaw; this.pitch = pitch; this.x = 0; this.z = 0; this.y = 0; this.height = 20; this.sun = norm([-0.42, 0.80, 0.36]); this.matrix = new Float32Array(16); this.light = new Float32Array(16); }
    update(view, reach) {
      const cy = Math.cos(this.yaw), sy = Math.sin(this.yaw), cp = Math.cos(this.pitch), sp = Math.sin(this.pitch);
      this.eye = [sy * cp, sp, cy * cp]; this.right = [cy, 0, -sy]; this.up = [-sy * sp, cp, -cy * sp];
      this.view = view; this.scale = view.h / this.height;              // pixels par unité
      ortho(this.matrix, this.right, this.up, this.eye, [this.x, this.y, this.z], view.w / this.scale / 2, this.height / 2, 90);
      const f = this.sun, r = norm(cross([0, 1, 0], f)), up = cross(f, r), span = reach || Math.max(view.w / this.scale, this.height * 1.3) * 0.62;
      ortho(this.light, r, up, f, [this.x, this.y, this.z], span, span, 80);
    }
    project(p) { const d = [p[0] - this.x, p[1] - this.y, p[2] - this.z]; return [this.view.x + this.view.w / 2 + dot(d, this.right) * this.scale, this.view.y + this.view.h / 2 - dot(d, this.up) * this.scale]; }
    // point du plan horizontal y sous un pixel
    ground(px, py, y = 0) {
      const a = (px - this.view.x - this.view.w / 2) / this.scale, b = -(py - this.view.y - this.view.h / 2) / this.scale;
      const o = [0, 1, 2].map(i => [this.x, this.y, this.z][i] + this.right[i] * a + this.up[i] * b), t = (y - o[1]) / this.eye[1];
      return [o[0] + this.eye[0] * t, o[2] + this.eye[2] * t];
    }
  };
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const norm = v => { const l = Math.hypot(...v); return v.map(x => x / l); };
  function ortho(m, r, u, f, c, hw, hh, depth) {
    for (let i = 0; i < 3; i++) { m[i * 4] = r[i] / hw; m[i * 4 + 1] = u[i] / hh; m[i * 4 + 2] = -f[i] / depth; m[i * 4 + 3] = 0; }
    m[12] = -dot(r, c) / hw; m[13] = -dot(u, c) / hh; m[14] = dot(f, c) / depth; m[15] = 1;
  }
})(globalThis.T = globalThis.T || {});
