// Moteur de rendu : WebGL2, instances, une ombre portée douce, matières jouées dans le shader.
// Aucune image chargée : tout ce qui est à l'écran est construit par le code.
(function (T) {
  'use strict';
  const OMBRE = 2048, FLOTS = 16;                      // 16 mots par instance

  const COMMUN = `#version 300 es
  precision highp float; precision highp int;`;
  const SOMMET = COMMUN + `
  layout(location=0) in vec3 a_p; layout(location=1) in vec3 a_n; layout(location=2) in vec4 a_c; layout(location=3) in vec4 a_e; layout(location=4) in vec2 a_uv;
  layout(location=5) in vec4 i_pos; layout(location=6) in vec4 i_ech; layout(location=7) in vec4 i_anim;
  layout(location=8) in vec4 i_t0; layout(location=9) in vec4 i_t1; layout(location=10) in vec4 i_t2; layout(location=11) in vec4 i_t3;
  uniform mat4 u_vp, u_ombre; uniform float u_t; uniform vec3 u_marque; uniform vec3 u_feuille;
  out vec3 v_n, v_c, v_w; out vec4 v_o; out vec2 v_uv; flat out int v_m; flat out vec2 v_lit;
  void main(){
    int m = int(a_c.a*255.+.5); vec3 p = a_p, n = a_n; float b = a_e.x;
    if (b > .5 && b < 5.) {                            // bras et jambes : un seul angle, calculé ici
      float cote = (b < 1.5 || b > 3.5) ? 1. : -1., a = sin(i_anim.x)*i_anim.y*cote;
      if (b < 2.5) a = mix(a*.8, i_anim.z < 1.5 ? -2.75 + sin(u_t*9.+b)*.25 : -1.15, step(.5, i_anim.z));
      if (b < 2.5 && i_anim.w > 0.) a = ((b < 1.5 ? floor(i_anim.w*.001) : mod(i_anim.w, 1000.))-400.)*.01;   // un geste à soi
      float py = a_e.y*.01, c = cos(a), s = sin(a), y = p.y-py;
      p.yz = vec2(py + y*c - p.z*s, y*s + p.z*c); n.yz = vec2(n.y*c - n.z*s, n.y*s + n.z*c);
    }
    if (i_anim.y > 0.) p.y += abs(sin(i_anim.x))*.05*min(1.,i_anim.y);
    p *= i_ech.xyz; n /= max(i_ech.xyz, vec3(.001));
    float c = cos(i_pos.w), s = sin(i_pos.w);
    p.xz = vec2(p.x*c + p.z*s, p.z*c - p.x*s); n.xz = vec2(n.x*c + n.z*s, n.z*c - n.x*s);
    vec3 w = p + i_pos.xyz;
    if (m == 3) w.xz += sin(u_t*1.3 + i_pos.x*.4 + i_pos.z*.3)*a_e.w*.0006*vec2(1.,.6);
    if (m == 15) w.y += sin(u_t*3. + w.x*2.)*.06;
    v_c = a_c.rgb;
    if (m == 2) v_c *= u_marque; else if (m == 3) v_c *= mix(u_feuille, i_t0.rgb, i_t0.a);
    else if (m == 5) v_c *= i_t0.rgb; else if (m == 6) v_c *= i_t1.rgb; else if (m == 7) v_c *= i_t2.rgb; else if (m == 8) v_c *= i_t3.rgb;
    v_n = n; v_w = w; v_uv = a_uv; v_m = m; v_lit = vec2(i_ech.w, a_e.w/255.);
    v_o = u_ombre*vec4(w + normalize(n)*.06, 1.);
    gl_Position = u_vp*vec4(w, 1.);
  }`;
  const PIXEL = COMMUN + `
  precision highp sampler2DShadow;
  in vec3 v_n, v_c, v_w; in vec4 v_o; in vec2 v_uv; flat in int v_m; flat in vec2 v_lit;
  uniform sampler2DShadow u_carte; uniform sampler2D u_signes;
  uniform vec3 u_soleil, u_lumiere, u_ciel, u_sol, u_oeil; uniform float u_t, u_nuit, u_force;
  out vec4 sortie;
  float h(vec2 p){ p = fract(p*vec2(123.34, 456.21)); p += dot(p, p+45.32); return fract(p.x*p.y); }
  float bruit(vec2 p){ vec2 i = floor(p), f = fract(p); f = f*f*(3.-2.*f); return mix(mix(h(i),h(i+vec2(1,0)),f.x), mix(h(i+vec2(0,1)),h(i+vec2(1,1)),f.x), f.y); }
  float ombre(){
    vec3 p = v_o.xyz*.5+.5; if (p.x<.0||p.x>1.||p.y<0.||p.y>1.||p.z>1.) return 1.;
    float r = 0., t = 1.2/${OMBRE}.; p.z -= .0006;
    r += texture(u_carte, p+vec3(-t,-t*.4,0)); r += texture(u_carte, p+vec3(t*.4,-t,0)); r += texture(u_carte, p+vec3(t,t*.4,0)); r += texture(u_carte, p+vec3(-t*.4,t,0));
    return r*.25;
  }
  void main(){
    vec3 n = normalize(v_n), c = v_c, feu = vec3(0.); float brill = 0.;
    if (v_m == 9) { vec4 s = texture(u_signes, v_uv); if (s.a < .35) discard; c = s.rgb; feu = c*u_nuit*.35; }
    if (v_m == 11) { float g = bruit(v_w.xz*.13)*.55 + bruit(v_w.xz*.9)*.3 + h(floor(v_w.xz*9.))*.15; c *= .86 + g*.26; }
    if (v_m == 12) c *= .93 + bruit(v_w.xz*2.2)*.08 + h(floor(v_w.xz*14.))*.05;
    if (v_m == 13) { vec2 q = v_w.xz/vec2(1.25,.8); q.x += mod(floor(q.y),2.)*.5; vec2 f = abs(fract(q)-.5); c *= .955 + h(floor(q))*.075 - step(.47, max(f.x,f.y))*.05; }
    c = pow(c, vec3(2.2));
    if (v_m == 1) {
      float occupe = step(v_lit.y, v_lit.x)*step(.001, v_lit.x);
      c = mix(vec3(.10,.19,.27), vec3(.42,.62,.74), clamp(.35 + bruit(v_w.xy*.5 + v_w.z*.3)*.7, 0., 1.));
      feu = occupe*u_nuit*vec3(1.9,1.15,.45)*(.65 + v_lit.y*.5); brill = .35; c = mix(c, c*.35, u_nuit);
    }
    if (v_m == 4) {
      float v = bruit(v_w.xz*.55 + u_t*vec2(.18,.11)) + bruit(v_w.xz*1.3 - u_t*vec2(.21,.16))*.6;
      c = mix(vec3(.035,.23,.33), vec3(.10,.44,.50), v*.6); brill = smoothstep(1.12, 1.32, v)*.8; n = vec3(0,1,0);
    }
    if (v_m == 10) feu = c*(.25 + u_nuit*2.2);
    float o = ombre(), d = max(dot(n, u_soleil), 0.);
    vec3 lum = u_lumiere*d*o + mix(u_sol, u_ciel, n.y*.5+.5);
    float bas = v_m == 11 || v_m == 12 || v_m == 13 || v_m == 4 ? 1. : .8 + .2*smoothstep(0., 1.6, v_w.y);
    vec3 r = c*lum*bas + feu;
    vec3 hv = normalize(u_soleil + u_oeil); r += u_lumiere*brill*(.12 + pow(max(dot(n, hv),0.), 40.))*o;
    r = r*u_force; r = r*(1.+r*.16)/(1.+r*.24); r = pow(max(r,0.), vec3(1./2.2));
    float g = dot(r, vec3(.3,.59,.11)); sortie = vec4(mix(vec3(g), r, 1.12), 1.);
  }`;
  const PIXEL_OMBRE = COMMUN + `
  in vec3 v_n, v_c, v_w; in vec4 v_o; in vec2 v_uv; flat in int v_m; flat in vec2 v_lit; uniform sampler2D u_signes;
  void main(){ if (v_m == 9 && texture(u_signes, v_uv).a < .35) discard; }`;
  // Halos des lampadaires et des phares : de la lumière ajoutée au sol.
  const SOMMET_HALO = COMMUN + `
  layout(location=0) in vec2 a_q; layout(location=1) in vec4 i_p; layout(location=2) in vec4 i_c; uniform mat4 u_vp; out vec2 v_q; out vec4 v_c;
  void main(){ v_q = a_q; v_c = i_c; vec2 d = vec2(sin(i_c.a), cos(i_c.a)); vec2 q = a_q; 
    vec2 w = i_c.a > 9. ? q*i_p.w : (d*(q.y*.5+.5)*1.9 + vec2(d.y,-d.x)*q.x*.62)*i_p.w;
    gl_Position = u_vp*vec4(i_p.x + w.x, i_p.y, i_p.z + w.y, 1.); }`;
  const PIXEL_HALO = COMMUN + `
  in vec2 v_q; in vec4 v_c; out vec4 s; void main(){ float a = v_c.a > 9. ? max(0., 1.-length(v_q)) : max(0.,1.-abs(v_q.x)*1.1)*smoothstep(1.,-.6,v_q.y)*smoothstep(-1.,-.8,v_q.y); s = vec4(v_c.rgb*a*a, 0.); }`;

  function programme(gl, vs, fs) {
    const p = gl.createProgram();
    for (const [t, src] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) {
      const s = gl.createShader(t); gl.shaderSource(s, src); gl.compileShader(s);
      if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error('Shader : ' + gl.getShaderInfoLog(s));
      gl.attachShader(p, s);
    }
    gl.linkProgram(p);
    if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error('Programme : ' + gl.getProgramInfoLog(p));
    const u = {}, n = gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS);
    for (let i = 0; i < n; i++) { const a = gl.getActiveUniform(p, i); u[a.name] = gl.getUniformLocation(p, a.name); }
    return { p, u };
  }

  // ------------------------------------------------------------------ matrices
  const mul = (a, b) => { const r = new Float32Array(16); for (let c = 0; c < 4; c++) for (let l = 0; l < 4; l++) { let s = 0; for (let k = 0; k < 4; k++) s += a[k * 4 + l] * b[c * 4 + k]; r[c * 4 + l] = s; } return r; };
  // Projection orthographique dans un repère (droite, haut, vers l'œil) centré sur un point.
  const orthographique = (d, h, o, c, lx, ly, pres) => {
    const p = v => v[0] * c[0] + v[1] * c[1] + v[2] * c[2];
    return new Float32Array([d[0] / lx, h[0] / ly, -o[0] / pres, 0, d[1] / lx, h[1] / ly, -o[1] / pres, 0, d[2] / lx, h[2] / ly, -o[2] / pres, 0, -p(d) / lx, -p(h) / ly, p(o) / pres, 1]);
  };
  const croix = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const unit = a => { const l = Math.hypot(...a); return a.map(v => v / l); };

  class Rendu {
    constructor(canvas) {
      const gl = this.gl = canvas.getContext('webgl2', { antialias: true, alpha: false, powerPreference: 'high-performance' });
      if (!gl) throw new Error('WebGL2 indisponible');
      this.canvas = canvas; this.maillages = new Map();
      this.scene = programme(gl, SOMMET, PIXEL); this.noir = programme(gl, SOMMET, PIXEL_OMBRE); this.halo = programme(gl, SOMMET_HALO, PIXEL_HALO);
      this.tampon = gl.createBuffer(); this.capacite = 0;
      this.f = new Float32Array(4096 * FLOTS); this.u = new Uint32Array(this.f.buffer);
      this.carte = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, this.carte);
      gl.texStorage2D(gl.TEXTURE_2D, 1, gl.DEPTH_COMPONENT24, OMBRE, OMBRE);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_COMPARE_MODE, gl.COMPARE_REF_TO_TEXTURE); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_COMPARE_FUNC, gl.LEQUAL);
      for (const k of [gl.TEXTURE_MIN_FILTER, gl.TEXTURE_MAG_FILTER]) gl.texParameteri(gl.TEXTURE_2D, k, gl.LINEAR);
      for (const k of [gl.TEXTURE_WRAP_S, gl.TEXTURE_WRAP_T]) gl.texParameteri(gl.TEXTURE_2D, k, gl.CLAMP_TO_EDGE);
      this.fbo = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, this.fbo);
      gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.TEXTURE_2D, this.carte, 0); gl.drawBuffers([gl.NONE]);
      gl.bindFramebuffer(gl.FRAMEBUFFER, null);
      this.signes = gl.createTexture();
      this.vaoHalo = gl.createVertexArray(); gl.bindVertexArray(this.vaoHalo);
      const q = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, q); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 1, -1, -1, 1, 1, 1]), gl.STATIC_DRAW);
      gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0);
      this.tamponHalo = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, this.tamponHalo);
      for (const [k, o] of [[1, 0], [2, 16]]) { gl.enableVertexAttribArray(k); gl.vertexAttribPointer(k, 4, gl.FLOAT, false, 32, o); gl.vertexAttribDivisor(k, 1); }
      gl.bindVertexArray(null);
      this.lots = new Map(); this.n = 0; this.tris = 0; this.dessins = 0;
      gl.enable(gl.DEPTH_TEST);
    }
    texte(canvas) {
      const gl = this.gl; gl.bindTexture(gl.TEXTURE_2D, this.signes);
      gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false);
      gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, canvas); gl.generateMipmap(gl.TEXTURE_2D);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
      const e = gl.getExtension('EXT_texture_filter_anisotropic'); if (e) gl.texParameterf(gl.TEXTURE_2D, e.TEXTURE_MAX_ANISOTROPY_EXT, 4);
    }
    // Un maillage est envoyé une fois ; `remplacer` sert au sol, qui change quand la ville grandit.
    maillage(nom, forme, options) {
      const gl = this.gl, vieux = this.maillages.get(nom);
      if (vieux) { gl.deleteBuffer(vieux.vb); gl.deleteBuffer(vieux.ib); gl.deleteVertexArray(vieux.vao); }
      const { sommets, indices } = forme.octets(), m = { nom, n: indices.length, vao: gl.createVertexArray(), vb: gl.createBuffer(), ib: gl.createBuffer(), rayon: forme.rayon(), sansOmbre: !!(options && options.sansOmbre) };
      gl.bindVertexArray(m.vao);
      gl.bindBuffer(gl.ARRAY_BUFFER, m.vb); gl.bufferData(gl.ARRAY_BUFFER, sommets, gl.STATIC_DRAW);
      const a = (k, t, type, norme, o) => { gl.enableVertexAttribArray(k); gl.vertexAttribPointer(k, t, type, norme, 32, o); };
      a(0, 3, gl.FLOAT, false, 0); a(1, 3, gl.BYTE, true, 12); a(2, 4, gl.UNSIGNED_BYTE, true, 16); a(3, 4, gl.UNSIGNED_BYTE, false, 20); a(4, 2, gl.FLOAT, false, 24);
      gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, m.ib); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, indices, gl.STATIC_DRAW);
      for (let k = 5; k < 12; k++) { gl.enableVertexAttribArray(k); gl.vertexAttribDivisor(k, 1); }
      gl.bindVertexArray(null);
      this.maillages.set(nom, m);
      return m;
    }
    // ---- une image
    commencer() { for (const l of this.lots.values()) l.length = 0; this.halos = []; }
    poser(m, inst) { let l = this.lots.get(m); if (!l) this.lots.set(m, l = []); l.push(inst); }
    finir(cam, lum) {
      const gl = this.gl; let n = 0;
      for (const l of this.lots.values()) n += l.length;
      if (n * FLOTS > this.f.length) { this.f = new Float32Array(Math.ceil(n * 1.4) * FLOTS); this.u = new Uint32Array(this.f.buffer); }
      let k = 0;
      for (const l of this.lots.values()) { l.debut = k; for (const i of l) { this.f.set(i, k * FLOTS); k++; } }
      gl.bindBuffer(gl.ARRAY_BUFFER, this.tampon);
      if (n > this.capacite) { this.capacite = Math.ceil(n * 1.4); gl.bufferData(gl.ARRAY_BUFFER, this.capacite * FLOTS * 4, gl.DYNAMIC_DRAW); }
      gl.bufferSubData(gl.ARRAY_BUFFER, 0, this.f, 0, n * FLOTS);
      this.n = n; this.tris = 0; this.dessins = 0;

      // l'ombre suit la vue, calée sur ses texels pour ne pas scintiller
      const L = lum.soleil, d = unit(croix([0, 1, 0], L)), h = croix(L, d), r = cam.rayon, pas = 2 * r / OMBRE, c = [cam.x, 0, cam.z];
      const sur = v => v[0] * c[0] + v[1] * c[1] + v[2] * c[2], a = Math.round(sur(d) / pas) * pas, b = Math.round(sur(h) / pas) * pas, e = sur(L);
      const centre = [0, 1, 2].map(i => d[i] * a + h[i] * b + L[i] * e), vpOmbre = orthographique(d, h, L, centre, r, r, r + 60);
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.fbo); gl.viewport(0, 0, OMBRE, OMBRE); gl.clear(gl.DEPTH_BUFFER_BIT);
      gl.enable(gl.POLYGON_OFFSET_FILL); gl.polygonOffset(1.6, 2);
      this.passe(this.noir, vpOmbre, vpOmbre, lum, true);
      gl.disable(gl.POLYGON_OFFSET_FILL);
      gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.viewport(0, 0, this.canvas.width, this.canvas.height);
      gl.clearColor(...lum.fond, 1); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
      this.passe(this.scene, cam.vp, vpOmbre, lum, false);
      if (lum.nuit > .02 && this.halos.length) {
        const f = new Float32Array(this.halos.length * 8); this.halos.forEach((q, i) => { f.set(q, i * 8); for (let j = 4; j < 7; j++) f[i * 8 + j] *= lum.nuit; });
        gl.useProgram(this.halo.p); gl.uniformMatrix4fv(this.halo.u.u_vp, false, cam.vp);
        gl.bindVertexArray(this.vaoHalo); gl.bindBuffer(gl.ARRAY_BUFFER, this.tamponHalo); gl.bufferData(gl.ARRAY_BUFFER, f, gl.DYNAMIC_DRAW);
        gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE); gl.depthMask(false);
        gl.drawArraysInstanced(gl.TRIANGLE_STRIP, 0, 4, this.halos.length);
        gl.depthMask(true); gl.disable(gl.BLEND);
      }
      gl.bindVertexArray(null);
    }
    passe(prog, vp, vpOmbre, lum, ombre) {
      const gl = this.gl, u = prog.u;
      gl.useProgram(prog.p);
      gl.uniformMatrix4fv(u.u_vp, false, vp); if (u.u_ombre) gl.uniformMatrix4fv(u.u_ombre, false, vpOmbre);
      gl.uniform1f(u.u_t, lum.t); if (u.u_marque) gl.uniform3fv(u.u_marque, lum.marque); if (u.u_feuille) gl.uniform3fv(u.u_feuille, lum.feuille);
      gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, this.signes); gl.uniform1i(u.u_signes, 1);
      gl.activeTexture(gl.TEXTURE0);
      if (!ombre) {
        gl.bindTexture(gl.TEXTURE_2D, this.carte); gl.uniform1i(u.u_carte, 0);
        gl.uniform3fv(u.u_soleil, lum.soleil); gl.uniform3fv(u.u_lumiere, lum.lumiere); gl.uniform3fv(u.u_ciel, lum.ciel); gl.uniform3fv(u.u_sol, lum.sol); gl.uniform3fv(u.u_oeil, lum.oeil);
        gl.uniform1f(u.u_nuit, lum.nuit); gl.uniform1f(u.u_force, lum.force);
      } else gl.bindTexture(gl.TEXTURE_2D, null);
      for (const [m, l] of this.lots) {
        if (!l.length || (ombre && m.sansOmbre)) continue;
        gl.bindVertexArray(m.vao); gl.bindBuffer(gl.ARRAY_BUFFER, this.tampon);
        const o = l.debut * FLOTS * 4;
        for (let k = 0; k < 3; k++) gl.vertexAttribPointer(5 + k, 4, gl.FLOAT, false, FLOTS * 4, o + k * 16);
        for (let k = 0; k < 4; k++) gl.vertexAttribPointer(8 + k, 4, gl.UNSIGNED_BYTE, true, FLOTS * 4, o + 48 + k * 4);
        gl.drawElementsInstanced(gl.TRIANGLES, m.n, gl.UNSIGNED_INT, 0, l.length);
        this.dessins++; this.tris += m.n / 3 * l.length;
      }
    }
  }

  // Une instance : position, orientation, échelle, éclairage, animation, quatre teintes.
  const cache = new Map();
  T.teinte = hex => { if (!cache.has(hex)) { const f = new Float32Array(1), u = new Uint32Array(f.buffer), v = parseInt(hex.length === 4 ? hex.slice(1).replace(/./g, '$&$&') : hex.slice(1), 16); u[0] = (254 << 24 | (v & 255) << 16 | (v >> 8 & 255) << 8 | v >> 16) >>> 0; cache.set(hex, u[0]); } return cache.get(hex); };
  T.instance = (x, y, z, yaw, o) => {
    o = o || {};
    const f = new Float32Array(FLOTS), u = new Uint32Array(f.buffer), e = o.e || 1;
    f[0] = x; f[1] = y; f[2] = z; f[3] = yaw || 0;
    f[4] = o.ex || e; f[5] = o.ey || e; f[6] = o.ez || e; f[7] = o.lit || 0;
    f[8] = o.phase || 0; f[9] = o.amp || 0; f[10] = o.pose || 0; f[11] = o.bras || 0;
    const t = o.t || []; for (let k = 0; k < 4; k++) u[12 + k] = t[k] ? T.teinte(t[k]) : k === 0 && o.neutre ? 0 : 0x00ffffff;
    return f;
  };
  T.Rendu = Rendu; T.mat = { mul, orthographique, croix, unit };
})(globalThis.T);
