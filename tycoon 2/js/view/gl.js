// Petit moteur WebGL2 : maillages à facettes, instances, ombres douces, halos, neige. Aucune dépendance.
(function () {
  'use strict';
  const COMMON = `#version 300 es
precision highp float;`;
  // Une instance : position + cap, échelle + inclinaison, teinte + réserve.
  const PLACE = `
layout(location=0) in vec3 aPos; layout(location=1) in vec3 aNor; layout(location=2) in vec4 aCol;
layout(location=3) in vec4 iA; layout(location=4) in vec4 iB; layout(location=5) in vec4 iC;
vec3 turn(vec3 p){ float c=cos(iB.w),s=sin(iB.w); p=vec3(p.x,p.y*c-p.z*s,p.y*s+p.z*c); c=cos(iA.w); s=sin(iA.w); return vec3(p.x*c+p.z*s,p.y,p.z*c-p.x*s); }`;
  const VS = COMMON + PLACE + `
uniform vec3 uR,uU,uF,uC; uniform vec2 uHalf; uniform vec3 uSR,uSU,uSF,uSC; uniform float uSize;
out vec3 vW; out vec3 vN; out vec3 vCol; flat out float vKind; out vec3 vS;
void main(){
  vec3 w=turn(aPos*iB.xyz)+iA.xyz; vW=w; vN=normalize(turn(aNor/iB.xyz));
  float k=floor(aCol.a*4.+.5); vKind=k; vCol=(k==1.||k==3.)?aCol.rgb*iC.rgb:aCol.rgb;
  vec3 d=w-uC; gl_Position=vec4(dot(uR,d)/uHalf.x,dot(uU,d)/uHalf.y,dot(uF,d)/180.,1.);
  vec3 q=w+vN*.09-uSC; vS=vec3(dot(uSR,q),dot(uSU,q),dot(uSF,q)/120.)/vec3(uSize,uSize,1.)*.5+.5;
}`;
  const FS = COMMON + `
in vec3 vW; in vec3 vN; in vec3 vCol; flat in float vKind; in vec3 vS;
uniform highp sampler2DShadow uShadow; uniform vec3 uSun; uniform vec3 uSunCol,uSky,uBounce; uniform float uNight,uTime,uTexel;
out vec4 oCol;
float hash(vec2 p){ p=fract(p*vec2(123.34,456.21)); p+=dot(p,p+45.32); return fract(p.x*p.y); }
float noise(vec2 p){ vec2 i=floor(p),f=fract(p); f=f*f*(3.-2.*f); return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y); }
void main(){
  if(vKind>=2.&&vKind<4.){ oCol=vec4(mix(vCol*.94,min(vCol*1.12+.04,vec3(1.)),uNight),1.); return; }
  vec3 n=normalize(vN); float l=max(0.,dot(n,uSun)), sh=1.;
  if(l>0.&&vS.x>0.&&vS.x<1.&&vS.y>0.&&vS.y<1.){
    sh=0.; for(int i=0;i<4;i++){ vec2 o=vec2(float(i&1)-.5,float(i>>1)-.5)*1.5*uTexel; sh+=texture(uShadow,vec3(vS.xy+o,vS.z-.0009)); } sh*=.25;
  }
  vec3 c=vCol;
  if(vKind==4.){ c*=.965+.05*noise(vW.xz*.35)+.02*noise(vW.xz*1.7); vec2 g=floor(vW.xz*7.); float s=hash(g); if(s>.985) c+=.10*(.5+.5*sin(uTime*1.7+s*4000.))*(sh*.7+.3); }
  vec3 light=mix(uBounce,uSky,n.y*.5+.5)+uSunCol*l*sh;
  oCol=vec4(c*light,1.);
}`;
  const SVS = COMMON + PLACE + `
uniform vec3 uSR,uSU,uSF,uSC; uniform float uSize;
void main(){ vec3 q=turn(aPos*iB.xyz)+iA.xyz-uSC; gl_Position=vec4(dot(uSR,q)/uSize,dot(uSU,q)/uSize,dot(uSF,q)/120.,1.); }`;
  const SFS = COMMON + `void main(){}`;
  // Lumières chaudes posées au sol, visibles à la tombée du jour.
  const HVS = COMMON + `
layout(location=3) in vec4 iA; layout(location=5) in vec4 iC; uniform vec3 uR,uU,uF,uC; uniform vec2 uHalf; out vec2 vP; out vec4 vT;
void main(){ vP=vec2(float(gl_VertexID&1)*2.-1.,float(gl_VertexID>>1)*2.-1.); vT=iC; vec3 d=iA.xyz+vec3(vP.x,0.,vP.y)*iA.w-uC; gl_Position=vec4(dot(uR,d)/uHalf.x,dot(uU,d)/uHalf.y,dot(uF,d)/180.-.004,1.); }`;
  const HFS = COMMON + `in vec2 vP; in vec4 vT; uniform float uNight; out vec4 oCol;
void main(){ float r=1.-min(1.,length(vP)); oCol=vec4(vT.rgb*r*r*vT.a*uNight,0.); }`;
  const NVS = COMMON + `
uniform vec3 uR,uU,uF,uC; uniform vec2 uHalf; uniform float uTime,uPix; out float vA;
float h(float n){ return fract(sin(n*12.9898)*43758.5453); }
void main(){ float i=float(gl_VertexID), a=h(i),b=h(i+.37),c=h(i+.71); float s=.5+.5*c;
  vec2 q=vec2(a+sin(uTime*.4+i)*.012+uTime*.008,b-uTime*(.022+.03*c)); vec3 p=uC; q-=vec2(dot(uR,p)/uHalf.x,dot(uU,p)/uHalf.y)*.5*s; q=fract(q)*2.-1.;
  gl_Position=vec4(q*1.04,-.5,1.); gl_PointSize=(2.+3.4*c)*uPix; vA=.35+.5*c; }`;
  const NFS = COMMON + `in float vA; out vec4 oCol; void main(){ float r=1.-min(1.,length(gl_PointCoord*2.-1.)); oCol=vec4(vec3(1.),1.)*min(1.,r*1.6)*vA; }`;

  const hex = c => typeof c === 'string' ? [1, 3, 5].map(k => parseInt(c.slice(k, k + 2), 16) / 255) : c;
  T.hex = hex;

  class Engine {
    constructor(canvas) {
      const gl = this.gl = canvas.getContext('webgl2', { antialias: true, alpha: false, powerPreference: 'high-performance' });
      if (!gl) throw new Error('WebGL 2 indisponible');
      this.canvas = canvas;
      this.meshes = new Map();
      this.main = this.program(VS, FS);
      this.cast = this.program(SVS, SFS);
      this.halo = this.program(HVS, HFS);
      this.snow = this.program(NVS, NFS);
      this.size = 2048;
      this.depth = gl.createTexture();
      gl.bindTexture(gl.TEXTURE_2D, this.depth);
      gl.texStorage2D(gl.TEXTURE_2D, 1, gl.DEPTH_COMPONENT24, this.size, this.size);
      for (const [k, v] of [[gl.TEXTURE_MIN_FILTER, gl.LINEAR], [gl.TEXTURE_MAG_FILTER, gl.LINEAR], [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE],
        [gl.TEXTURE_COMPARE_MODE, gl.COMPARE_REF_TO_TEXTURE], [gl.TEXTURE_COMPARE_FUNC, gl.LEQUAL]]) gl.texParameteri(gl.TEXTURE_2D, k, v);
      this.target = gl.createFramebuffer();
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.target);
      gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.TEXTURE_2D, this.depth, 0);
      gl.drawBuffers([gl.NONE]);
      gl.bindFramebuffer(gl.FRAMEBUFFER, null);
      this.empty = gl.createVertexArray();
    }
    program(vs, fs) {
      const gl = this.gl, p = gl.createProgram();
      for (const [type, src] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) {
        const s = gl.createShader(type);
        gl.shaderSource(s, src);
        gl.compileShader(s);
        if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(s) || 'nuanceur');
        gl.attachShader(p, s);
      }
      gl.linkProgram(p);
      if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(p) || 'programme');
      const u = {};
      for (let i = gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS) - 1; i >= 0; i--) { const n = gl.getActiveUniform(p, i).name; u[n] = gl.getUniformLocation(p, n); }
      return { p, u };
    }
    // Sommet : position 3 flottants, normale 3 octets signés + 1, couleur 4 octets.
    upload(name, geo) {
      const gl = this.gl, n = geo.length / 10, buf = new ArrayBuffer(n * 20), f = new Float32Array(buf), b = new Int8Array(buf), u = new Uint8Array(buf);
      for (let i = 0; i < n; i++) {
        const o = i * 10, q = i * 20;
        f[i * 5] = geo[o]; f[i * 5 + 1] = geo[o + 1]; f[i * 5 + 2] = geo[o + 2];
        for (let k = 0; k < 3; k++) { b[q + 12 + k] = Math.round(geo[o + 3 + k] * 127); u[q + 16 + k] = Math.round(Math.max(0, Math.min(1, geo[o + 6 + k])) * 255); }
        u[q + 19] = Math.round(geo[o + 9] / 4 * 255);
      }
      const old = this.meshes.get(name), vbo = old ? old.vbo : gl.createBuffer();
      gl.bindBuffer(gl.ARRAY_BUFFER, vbo);
      gl.bufferData(gl.ARRAY_BUFFER, buf, gl.STATIC_DRAW);
      const mesh = old || { vbo, name };
      mesh.count = n;
      this.meshes.set(name, mesh);
      return mesh;
    }
    batch(mesh, fixed, shadow) { return new Batch(this, mesh, fixed, shadow !== false); }

    render(view, sun, batches, halos, options) {
      const gl = this.gl, S = this.size;
      gl.bindVertexArray(null);
      gl.enable(gl.DEPTH_TEST);
      gl.depthMask(true);
      gl.disable(gl.BLEND);
      for (const b of batches) b.push();
      halos.push();
      // Le cadre d'ombre suit la vue, aligné sur sa propre grille pour ne pas scintiller.
      const size = Math.max(16, Math.hypot(view.half[0], view.half[1] / Math.sin(view.pitch)) + 5), cell = 2 * size / S, d = sun.dir;
      const n = Math.hypot(d[0], d[2]) || 1, sr = [d[2] / n, 0, -d[0] / n], sf = [-d[0], -d[1], -d[2]];
      const su = [sf[1] * sr[2] - sf[2] * sr[1], sf[2] * sr[0] - sf[0] * sr[2], sf[0] * sr[1] - sf[1] * sr[0]];
      const c = view.center, a = Math.round((sr[0] * c[0] + sr[2] * c[2]) / cell) * cell, e = Math.round((su[0] * c[0] + su[1] * c[1] + su[2] * c[2]) / cell) * cell, g = sf[0] * c[0] + sf[1] * c[1] + sf[2] * c[2];
      const sc = [0, 1, 2].map(k => sr[k] * a + su[k] * e + sf[k] * g);
      const shadow = p => { gl.uniform3fv(p.u.uSR, sr); gl.uniform3fv(p.u.uSU, su); gl.uniform3fv(p.u.uSF, sf); gl.uniform3fv(p.u.uSC, sc); gl.uniform1f(p.u.uSize, size); };
      const look = p => { gl.uniform3fv(p.u.uR, view.right); gl.uniform3fv(p.u.uU, view.up); gl.uniform3fv(p.u.uF, view.forward); gl.uniform3fv(p.u.uC, view.center); gl.uniform2fv(p.u.uHalf, view.half); };
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.target);
      gl.viewport(0, 0, S, S);
      gl.clear(gl.DEPTH_BUFFER_BIT);
      gl.useProgram(this.cast.p);
      shadow(this.cast);
      for (const b of batches) if (b.shadow) b.draw();
      gl.bindFramebuffer(gl.FRAMEBUFFER, null);
      gl.viewport(0, 0, this.canvas.width, this.canvas.height);
      gl.clearColor(sun.clear[0], sun.clear[1], sun.clear[2], 1);
      gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
      const m = this.main;
      gl.useProgram(m.p);
      look(m);
      shadow(m);
      gl.activeTexture(gl.TEXTURE0);
      gl.bindTexture(gl.TEXTURE_2D, this.depth);
      gl.uniform1i(m.u.uShadow, 0);
      gl.uniform1f(m.u.uTexel, 1 / S);
      gl.uniform3fv(m.u.uSun, d);
      gl.uniform3fv(m.u.uSunCol, sun.color);
      gl.uniform3fv(m.u.uSky, sun.sky);
      gl.uniform3fv(m.u.uBounce, sun.bounce);
      gl.uniform1f(m.u.uNight, sun.night);
      gl.uniform1f(m.u.uTime, options.time);
      for (const b of batches) b.draw();
      gl.enable(gl.BLEND);
      gl.depthMask(false);
      if (sun.night > .02 && halos.n) {
        gl.useProgram(this.halo.p);
        look(this.halo);
        gl.uniform1f(this.halo.u.uNight, sun.night);
        gl.blendFunc(gl.ONE, gl.ONE);
        gl.bindVertexArray(halos.vao);
        gl.drawArraysInstanced(gl.TRIANGLE_STRIP, 0, 4, halos.n);
      }
      if (options.flakes > 0) {
        gl.useProgram(this.snow.p);
        look(this.snow);
        gl.uniform1f(this.snow.u.uTime, options.time);
        gl.uniform1f(this.snow.u.uPix, options.pixel);
        gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
        gl.disable(gl.DEPTH_TEST);
        gl.bindVertexArray(this.empty);
        gl.drawArrays(gl.POINTS, 0, options.flakes);
      }
      gl.bindVertexArray(null);
    }
  }

  // Une liste d'instances d'un même maillage.
  class Batch {
    constructor(engine, mesh, fixed, shadow) {
      const gl = engine.gl;
      this.e = engine; this.fixed = fixed; this.shadow = shadow; this.n = 0; this.dirty = true;
      this.data = new Float32Array(12 * 16);
      this.buffer = gl.createBuffer();
      this.vao = gl.createVertexArray();
      gl.bindVertexArray(this.vao);
      if (mesh) {
        this.mesh = mesh;
        gl.bindBuffer(gl.ARRAY_BUFFER, mesh.vbo);
        gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 3, gl.FLOAT, false, 20, 0);
        gl.enableVertexAttribArray(1); gl.vertexAttribPointer(1, 3, gl.BYTE, true, 20, 12);
        gl.enableVertexAttribArray(2); gl.vertexAttribPointer(2, 4, gl.UNSIGNED_BYTE, true, 20, 16);
      }
      gl.bindBuffer(gl.ARRAY_BUFFER, this.buffer);
      for (let k = 0; k < 3; k++) { gl.enableVertexAttribArray(3 + k); gl.vertexAttribPointer(3 + k, 4, gl.FLOAT, false, 48, 16 * k); gl.vertexAttribDivisor(3 + k, 1); }
      gl.bindVertexArray(null);
    }
    clear() { this.n = 0; this.dirty = true; return this; }
    add(x, y, z, yaw, sx, sy, sz, pitch, tint, extra) {
      let o = this.n * 12;
      if (o + 12 > this.data.length) { const d = new Float32Array(this.data.length * 2); d.set(this.data); this.data = d; }
      const d = this.data;
      d[o++] = x; d[o++] = y; d[o++] = z; d[o++] = yaw || 0;
      d[o++] = sx === undefined ? 1 : sx; d[o++] = sy === undefined ? 1 : sy; d[o++] = sz === undefined ? 1 : sz; d[o++] = pitch || 0;
      if (tint) { d[o++] = tint[0]; d[o++] = tint[1]; d[o++] = tint[2]; } else { d[o++] = 1; d[o++] = 1; d[o++] = 1; }
      d[o] = extra === undefined ? 1 : extra;
      this.n++;
      this.dirty = true;
    }
    push() {
      if (!this.dirty) return;
      this.dirty = false;
      if (!this.n) return;
      const gl = this.e.gl;
      gl.bindBuffer(gl.ARRAY_BUFFER, this.buffer);
      gl.bufferData(gl.ARRAY_BUFFER, this.data.subarray(0, this.n * 12), this.fixed ? gl.STATIC_DRAW : gl.DYNAMIC_DRAW);
    }
    draw() {
      if (!this.n || !this.mesh.count) return;
      const gl = this.e.gl;
      gl.bindVertexArray(this.vao);
      gl.drawArraysInstanced(gl.TRIANGLES, 0, this.mesh.count, this.n);
    }
  }
  T.Engine = Engine;
})();
