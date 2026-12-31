// Le rendu : WebGL2 sans bibliothèque. Tient le rôle d'URP dans le dépôt : une lumière, une carte d'ombres, des instances.
// Repère de Unity gardé : x vers l'est, y vers le haut, z vers le nord.
var Usine = Usine || {};

(function (U) {
  'use strict';
  const STRIDE = 24, INSTANCE = 12, SHADOW = 2048;

  const VERTEX = `#version 300 es
  layout(location=0) in vec3 p; layout(location=1) in vec3 n; layout(location=2) in vec4 c; layout(location=3) in vec4 m;
  layout(location=4) in vec4 a; layout(location=5) in vec4 b; layout(location=6) in vec4 t;
  uniform mat4 view, sun; uniform float time;
  out vec3 vn, vw, vc; out vec4 vs; out vec3 vm;
  vec3 turn(vec3 v) {
    float s = sin(a.w), k = cos(a.w);
    v = vec3(v.x * k - v.y * s, v.x * s + v.y * k, v.z);
    return vec3(v.x * b.x - v.z * b.y, v.y, v.x * b.y + v.z * b.x);
  }
  void main() {
    vec3 w = turn(p * vec3(b.z, b.w, b.z)) + a.xyz;
    w.x += m.w * .09 * sin(time * 1.6 + w.x * .7 + w.z * .4);          // feuillages
    vn = normalize(turn(n / vec3(b.z, b.w, b.z))); vw = w; vc = mix(c.rgb, t.rgb, m.x); vm = vec3(m.y + t.a, m.z, m.x);
    vs = sun * vec4(w + vn * .035, 1.); gl_Position = view * vec4(w, 1.);
  }`;
  const FRAGMENT = `#version 300 es
  precision highp float; precision highp sampler2DShadow;
  in vec3 vn, vw, vc; in vec4 vs; in vec3 vm; out vec4 o;
  uniform sampler2DShadow map; uniform vec3 light, eye; uniform float shade;
  float lit() {
    vec3 q = vs.xyz * .5 + .5; if (q.x < 0. || q.y < 0. || q.x > 1. || q.y > 1. || q.z > 1.) return 1.;
    float s = 0.; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) s += texture(map, vec3(q.xy + vec2(i, j) * ${(1.1 / SHADOW).toFixed(7)}, q.z - .0012));
    return s / 9.;
  }
  void main() {
    vec3 n = normalize(vn), base = pow(vc, vec3(2.2));
    float d = max(0., dot(n, light)), s = d > 0. ? mix(1., lit(), shade) : 0.;
    vec3 sky = mix(vec3(.40, .38, .40), vec3(.46, .56, .74), n.y * .5 + .5);
    float ground = mix(.86, 1., smoothstep(0., 1.1, vw.y + n.y * 2.));
    vec3 k = base * (sky * ground + vec3(1.16, 1.02, .82) * d * s);
    vec3 h = normalize(light - eye);
    k += vm.y * (vec3(.9) * pow(max(0., dot(n, h)), 46.) * s + vec3(.16, .2, .26) * pow(1. - max(0., dot(n, -eye)), 3.) + vec3(.05, .07, .1) * smoothstep(.2, .9, n.y));
    k = mix(k, base * 1.9, clamp(vm.x, 0., 1.));
    k = k * (1. + k * .05) / (1. + k * .34);                              // épaule douce : les blancs gardent du modelé
    o = vec4(pow(k * 1.04, vec3(1. / 2.2)), 1.);
  }`;
  const DEPTH = `#version 300 es
  precision mediump float; void main() {}`;
  const SIGN_V = `#version 300 es
  layout(location=0) in vec3 p; layout(location=1) in vec2 u; uniform mat4 view; out vec2 vu; void main() { vu = u; gl_Position = view * vec4(p, 1.); }`;
  const SIGN_F = `#version 300 es
  precision mediump float; in vec2 vu; out vec4 o; uniform sampler2D atlas; void main() { o = texture(atlas, vu); if (o.a < .04) discard; }`;

  class Renderer {
    constructor(canvas) {
      const gl = this.gl = canvas.getContext('webgl2', { antialias: true, alpha: false, powerPreference: 'high-performance' });
      if (!gl) throw new Error('WebGL2 indisponible');
      this.canvas = canvas;
      this.main = this.program(VERTEX, FRAGMENT); this.depth = this.program(VERTEX, DEPTH); this.sign = this.program(SIGN_V, SIGN_F);
      this.map = gl.createTexture();
      gl.bindTexture(gl.TEXTURE_2D, this.map);
      gl.texStorage2D(gl.TEXTURE_2D, 1, gl.DEPTH_COMPONENT24, SHADOW, SHADOW);
      for (const [k, v] of [[gl.TEXTURE_MIN_FILTER, gl.LINEAR], [gl.TEXTURE_MAG_FILTER, gl.LINEAR], [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE], [gl.TEXTURE_COMPARE_MODE, gl.COMPARE_REF_TO_TEXTURE], [gl.TEXTURE_COMPARE_FUNC, gl.LEQUAL]]) gl.texParameteri(gl.TEXTURE_2D, k, v);
      this.shadow = gl.createFramebuffer();
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.shadow);
      gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.TEXTURE_2D, this.map, 0);
      gl.drawBuffers([gl.NONE]);
      gl.bindFramebuffer(gl.FRAMEBUFFER, null);
      this.batches = new Map();                      // géométrie → liste d'instances
      this.fixed = [];                               // morceaux de décor, une instance chacun
      this.one = gl.createBuffer();
      gl.bindBuffer(gl.ARRAY_BUFFER, this.one);
      gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([0, 0, 0, 0, 1, 0, 1, 1, 1, 1, 1, 0]), gl.STATIC_DRAW);
      const l = [-.46, .8, -.42], q = Math.hypot(...l);
      this.light = l.map(v => v / q);
      this.stats = { triangles: 0, calls: 0 };
    }

    program(vs, fs) {
      const gl = this.gl, p = gl.createProgram();
      for (const [type, source] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) {
        const s = gl.createShader(type);
        gl.shaderSource(s, source.trim()); gl.compileShader(s);
        if (!gl.getShaderParameter(s, gl.COMPILE_STATUS) && !gl.isContextLost()) throw new Error(gl.getShaderInfoLog(s));
        gl.attachShader(p, s);
      }
      gl.linkProgram(p);
      if (!gl.getProgramParameter(p, gl.LINK_STATUS) && !gl.isContextLost()) throw new Error(gl.getProgramInfoLog(p));
      const u = {};
      for (let i = 0; i < gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS); i++) { const n = gl.getActiveUniform(p, i).name; u[n] = gl.getUniformLocation(p, n); }
      return { p, u };
    }

    // Envoie un maillage du kit à la carte graphique.
    upload(mesh) {
      const gl = this.gl, vao = gl.createVertexArray(), vb = gl.createBuffer(), ib = gl.createBuffer(), { vertices, indices } = mesh.pack();
      gl.bindVertexArray(vao);
      gl.bindBuffer(gl.ARRAY_BUFFER, vb); gl.bufferData(gl.ARRAY_BUFFER, vertices, gl.STATIC_DRAW);
      gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, ib); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, indices, gl.STATIC_DRAW);
      gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 3, gl.FLOAT, false, STRIDE, 0);
      gl.enableVertexAttribArray(1); gl.vertexAttribPointer(1, 3, gl.BYTE, true, STRIDE, 12);
      gl.enableVertexAttribArray(2); gl.vertexAttribPointer(2, 4, gl.UNSIGNED_BYTE, true, STRIDE, 16);
      gl.enableVertexAttribArray(3); gl.vertexAttribPointer(3, 4, gl.UNSIGNED_BYTE, true, STRIDE, 20);
      gl.bindBuffer(gl.ARRAY_BUFFER, this.one); this.instanced();
      gl.bindVertexArray(null);
      return { vao, vb, ib, count: indices.length, buffer: null, data: null, used: 0 };
    }
    instanced() {
      const gl = this.gl;
      for (let k = 0; k < 3; k++) { gl.enableVertexAttribArray(4 + k); gl.vertexAttribPointer(4 + k, 4, gl.FLOAT, false, INSTANCE * 4, k * 16); gl.vertexAttribDivisor(4 + k, 1); }
    }
    free(g) { if (!g) return; const gl = this.gl; gl.deleteVertexArray(g.vao); gl.deleteBuffer(g.vb); gl.deleteBuffer(g.ib); if (g.buffer) gl.deleteBuffer(g.buffer); }

    // Une instance de plus pour cette image. s : échelle au sol, sy : échelle verticale.
    put(g, x, y, z, dx = 1, dz = 0, color = null, s = 1, sy = s, pitch = 0, glow = 0) {
      if (!g.data) g.data = new Float32Array(INSTANCE * 16);
      else if ((g.used + 1) * INSTANCE > g.data.length) { const d = new Float32Array(g.data.length * 2); d.set(g.data); g.data = d; }
      const d = g.data, o = g.used++ * INSTANCE;
      d[o] = x; d[o + 1] = y; d[o + 2] = z; d[o + 3] = pitch; d[o + 4] = dx; d[o + 5] = dz; d[o + 6] = s; d[o + 7] = sy;
      if (color) { d[o + 8] = color[0]; d[o + 9] = color[1]; d[o + 10] = color[2]; } else d[o + 8] = d[o + 9] = d[o + 10] = 1;
      d[o + 11] = glow;
      if (g.used === 1) this.live.push(g);
    }
    begin() { this.live = []; }

    setSigns(quads, canvas) {
      const gl = this.gl, s = this.signs || (this.signs = { vao: gl.createVertexArray(), vb: gl.createBuffer(), tex: gl.createTexture(), n: 0 });
      gl.bindVertexArray(s.vao); gl.bindBuffer(gl.ARRAY_BUFFER, s.vb); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(quads), gl.STATIC_DRAW);
      gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 3, gl.FLOAT, false, 20, 0);
      gl.enableVertexAttribArray(1); gl.vertexAttribPointer(1, 2, gl.FLOAT, false, 20, 12);
      gl.bindVertexArray(null);
      gl.bindTexture(gl.TEXTURE_2D, s.tex);
      gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, canvas); gl.generateMipmap(gl.TEXTURE_2D);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR);
      s.n = quads.length / 5;
    }

    pass(program, uniforms) {
      const gl = this.gl, st = this.stats;
      gl.useProgram(program.p);
      for (const k in uniforms) { const l = program.u[k], v = uniforms[k]; if (!l) continue; v.length === 16 ? gl.uniformMatrix4fv(l, false, v) : v.length === 3 ? gl.uniform3fv(l, v) : gl.uniform1f(l, v); }
      for (const g of this.fixed) { gl.bindVertexArray(g.vao); gl.drawElements(gl.TRIANGLES, g.count, gl.UNSIGNED_INT, 0); st.calls++; st.triangles += g.count / 3; }
      for (const g of this.live) { gl.bindVertexArray(g.vao); gl.drawElementsInstanced(gl.TRIANGLES, g.count, gl.UNSIGNED_INT, 0, g.used); st.calls++; st.triangles += g.count / 3 * g.used; }
    }

    render(camera, time, sky, shadows) {
      const gl = this.gl;
      if (gl.isContextLost()) { for (const g of this.live) g.used = 0; return; }
      this.stats.calls = this.stats.triangles = 0;
      for (const g of this.live) {
        if (!g.buffer) { g.buffer = gl.createBuffer(); gl.bindVertexArray(g.vao); gl.bindBuffer(gl.ARRAY_BUFFER, g.buffer); this.instanced(); gl.bindVertexArray(null); }
        gl.bindBuffer(gl.ARRAY_BUFFER, g.buffer); gl.bufferData(gl.ARRAY_BUFFER, g.data.subarray(0, g.used * INSTANCE), gl.DYNAMIC_DRAW);
      }
      gl.enable(gl.DEPTH_TEST);
      const sun = this.sunMatrix(camera);
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.shadow);
      gl.viewport(0, 0, SHADOW, SHADOW);
      gl.clear(gl.DEPTH_BUFFER_BIT);
      gl.enable(gl.POLYGON_OFFSET_FILL); gl.polygonOffset(1.6, 2);
      if (shadows) this.pass(this.depth, { view: sun, sun, time });
      gl.disable(gl.POLYGON_OFFSET_FILL);
      gl.bindFramebuffer(gl.FRAMEBUFFER, null);
      gl.viewport(0, 0, this.canvas.width, this.canvas.height);
      gl.clearColor(sky[0], sky[1], sky[2], 1);
      gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
      gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, this.map);
      this.pass(this.main, { view: camera.matrix, sun, light: this.light, eye: camera.forward, time, shade: shadows ? .93 : 0 });
      const s = this.signs;
      if (s && s.n) {
        gl.useProgram(this.sign.p); gl.uniformMatrix4fv(this.sign.u.view, false, camera.matrix);
        gl.enable(gl.BLEND); gl.blendFunc(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA);
        gl.bindTexture(gl.TEXTURE_2D, s.tex); gl.bindVertexArray(s.vao); gl.drawArrays(gl.TRIANGLES, 0, s.n);
        gl.disable(gl.BLEND);
      }
      gl.bindVertexArray(null);
      for (const g of this.live) g.used = 0;
    }

    // L'ombre couvre ce que la caméra voit, calée sur ses propres pixels pour ne pas scintiller.
    sunMatrix(camera) {
      const f = this.light.map(v => -v), r = [f[2], 0, -f[0]], q = Math.hypot(...r); r[0] /= q; r[2] /= q;
      const u = [f[1] * r[2] - f[2] * r[1], f[2] * r[0] - f[0] * r[2], f[0] * r[1] - f[1] * r[0]];
      const size = Math.ceil(camera.reach * 1.12), step = 2 * size / SHADOW, dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
      const c = [camera.x, 0, camera.z], cr = Math.round(dot(c, r) / step) * step, cu = Math.round(dot(c, u) / step) * step, cf = dot(c, f), far = 110;
      return new Float32Array([r[0] / size, u[0] / size, f[0] / far, 0, r[1] / size, u[1] / size, f[1] / far, 0, r[2] / size, u[2] / size, f[2] / far, 0, -cr / size, -cu / size, -cf / far, 1]);
    }
  }
  Renderer.STRIDE = STRIDE;
  U.Renderer = Renderer;
})(Usine);
