// Petit moteur WebGL2 : objets répétés, une ombre portée, un sol peint par le shader. Aucune bibliothèque.
(function (TF) {
  'use strict';
  const LIGHT = [-0.46, 0.78, -0.42];
  { const n = Math.hypot(...LIGHT); LIGHT.forEach((v, i) => { LIGHT[i] = v / n; }); }

  const HEAD = '#version 300 es\nprecision highp float;precision highp sampler2DShadow;\n';
  const VERTEX = `${HEAD}
layout(location=0) in vec3 aPos;layout(location=1) in vec3 aNor;layout(location=2) in vec4 aCol;
layout(location=3) in vec4 i0;layout(location=4) in vec4 i1;layout(location=5) in vec4 i2;layout(location=6) in vec4 iTint;
uniform mat4 uView,uSun;out vec3 vN,vW;out vec4 vS;flat out float vM;out vec3 vC;out float vF;
void main(){vec4 p=vec4(aPos,1.);vec3 w=vec3(dot(i0,p),dot(i1,p),dot(i2,p));vN=vec3(dot(i0.xyz,aNor),dot(i1.xyz,aNor),dot(i2.xyz,aNor));
vW=w;vM=aCol.a;vC=aCol.a>4.5?aCol.rgb*iTint.rgb:aCol.rgb;vF=iTint.a;vS=uSun*vec4(w,1.);gl_Position=uView*vec4(w,1.);}`;
  const SHADE = `
uniform sampler2DShadow uShadow;uniform vec3 uL,uEye;uniform float uTime;
float shadow(vec4 s,float bias){vec3 p=s.xyz*.5+.5;if(p.x<0.||p.x>1.||p.y<0.||p.y>1.||p.z>1.)return 1.;p.z-=bias;float t=1./2048.,a=0.;
for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)a+=texture(uShadow,vec3(p.xy+vec2(x,y)*t*1.15,p.z));return a/9.;}
vec3 lit(vec3 c,float d,float up){return c*(mix(vec3(.50,.57,.76),vec3(1.09,1.03,.94),d)+vec3(.05,.07,.10)*up);}`;
  const FRAGMENT = `${HEAD}in vec3 vN,vW;in vec4 vS;flat in float vM;in vec3 vC;in float vF;out vec4 o;${SHADE}
void main(){vec3 n=normalize(vN);if(dot(n,uEye)<0.)n=-n;float nl=max(dot(n,uL),0.),d=smoothstep(0.,.62,nl);d*=shadow(vS,.0016+.002*(1.-nl));
vec3 h=normalize(uL+uEye),r=reflect(-uEye,n);float s=max(dot(n,h),0.),m=vM>4.5?vM-5.:vM,fr=pow(1.-max(dot(n,uEye),0.),3.);vec3 c=lit(vC,d,n.y*.5+.5);
if(m>.5&&m<1.5)c+=vec3(1.,.98,.95)*(pow(s,70.)*.75*(.25+.75*d)+fr*.16+smoothstep(.55,.95,r.y)*.07);
else if(m>1.5&&m<2.5)c=vC*(.52+.42*smoothstep(-.25,.75,r.y)+.28*d)+vec3(1.,.95,.8)*pow(s,38.)*.75*(.3+.7*d);
else if(m>2.5&&m<3.5)c=vC*1.04;
else if(m>3.5)c=mix(c,vec3(.86,.97,1.),.18+.2*sin(vW.x*5.+vW.z*4.+vW.y*7.-uTime*5.))+pow(s,40.)*.5;
o=vec4(mix(c,vec3(1.,.95,.72),vF),1.);}`;
  const DEPTH_V = `${HEAD}layout(location=0) in vec3 aPos;layout(location=3) in vec4 i0;layout(location=4) in vec4 i1;layout(location=5) in vec4 i2;uniform mat4 uSun;
void main(){vec4 p=vec4(aPos,1.);gl_Position=uSun*vec4(dot(i0,p),dot(i1,p),dot(i2,p),1.);}`;
  const DEPTH_F = `${HEAD}void main(){}`;

  const RECTS = 34;
  const GROUND_V = `${HEAD}layout(location=0) in vec2 aPos;uniform mat4 uView,uSun;uniform vec4 uArea;out vec2 vP;out vec4 vS;
void main(){vP=uArea.xy+aPos*uArea.zw;vec4 w=vec4(vP.x,0.,vP.y,1.);vS=uSun*w;gl_Position=uView*w;}`;
  const GROUND_F = `${HEAD}in vec2 vP;in vec4 vS;out vec4 o;${SHADE}
uniform vec4 uRect[${RECTS}];uniform vec4 uTone[${RECTS}];uniform int uCount;uniform vec4 uYard;uniform float uBays[7];uniform float uPx;
float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
float noise(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);}
float box(vec2 p,vec4 r,float k){vec2 q=abs(p-r.xy)-r.zw+k;return length(max(q,0.))+min(max(q.x,q.y),0.)-k;}
float road(vec2 p){p.x=abs(p.x);return p.x<34.?abs(p.y+18.):p.y>-42.?abs(length(p-vec2(34.,-42.))-24.):abs(p.x-58.);}
float along(vec2 p){float x=abs(p.x);return x<34.?p.x:p.y>-42.?sign(p.x)*(34.+atan(x-34.,p.y+42.)*24.):sign(p.x)*(34.+37.7-(p.y+42.));}
float in_(float d){return clamp(.5-d/uPx,0.,1.);}
void main(){vec2 p=vP;float n=noise(p*.13)*.65+noise(p*.45)*.35;
vec3 c=mix(vec3(.475,.690,.275),vec3(.585,.785,.345),smoothstep(.25,.75,n));c*=.985+.03*step(.5,fract((p.x+p.y*.35)*.11));
float tuft=hash(floor(p*2.6));c*=1.-.05*step(.93,tuft);
float slab=1e3,yard=box(p,uYard,1.2),rd=road(p)-3.35;
for(int i=0;i<uCount;i++)slab=min(slab,box(p,uRect[i],1.1));
float all=min(slab,min(yard,rd));c=mix(c,vec3(.70,.80,.46),in_(all-.75)*.55);
c=mix(c,vec3(.965,.925,.835),in_(min(yard,rd)-.34));
vec3 a=vec3(.392,.427,.482)*(.97+.06*noise(p*2.));c=mix(c,a,in_(min(yard,rd)));
float t=along(p),w=.07;if(rd<0.&&yard>.4){c=mix(c,vec3(.97,.96,.90),in_(abs(rd+3.35)-w)*step(.5,fract(t/3.2))*step(.3,yard));c=mix(c,vec3(.97,.96,.90),in_(abs(rd+.42)-.05)*.75);}
for(int i=0;i<7;i++){float x=uBays[i];if(x<-50.)continue;vec3 y=i==6?vec3(.55,.85,1.):vec3(1.,.80,.27);float side=max(abs(abs(p.x-x)-1.55)-.07,abs(p.y+4.3)-2.5);c=mix(c,y,in_(side));
vec2 q=vec2(abs(p.x-x),p.y+7.7);c=mix(c,y,in_(max(abs(q.y+q.x*.8)-.12,q.x-.55))*.9);}
if(slab<1.){c=mix(c,vec3(.985,.955,.885),in_(slab-.30));for(int i=0;i<uCount;i++){float d=box(p,uRect[i],1.);if(d<.2){vec3 k=uTone[i].rgb;vec2 g=floor(p/1.25);k*=1.-.028*mod(g.x+g.y,2.);
k=mix(k,vec3(1.),in_(abs(d+.22)-.055)*.55*uTone[i].a);c=mix(c,k,in_(d));}}}
c=lit(c,mix(.0,.93,shadow(vS,.0012)),.6);o=vec4(c,1.);}`;

  // ------------------------------------------------------------------ matrices : trois lignes de quatre nombres
  const mat = (x, y, z, ry = 0, s = 1, rx = 0, rz = 0, sy = s, sz = s) => {
    const a = Math.cos(ry), b = Math.sin(ry), c = Math.cos(rx), d = Math.sin(rx), e = Math.cos(rz), f = Math.sin(rz);
    return [(a * e + b * d * f) * s, (b * d * e - a * f) * sy, b * c * sz, x, c * f * s, c * e * sy, -d * sz, y, (a * d * f - b * e) * s, (b * f + a * d * e) * sy, a * c * sz, z];
  };
  const mul = (A, B) => {
    const o = new Array(12);
    for (let r = 0; r < 3; r++) for (let k = 0; k < 4; k++) o[r * 4 + k] = A[r * 4] * B[k] + A[r * 4 + 1] * B[4 + k] + A[r * 4 + 2] * B[8 + k] + (k === 3 ? A[r * 4 + 3] : 0);
    return o;
  };

  class Scene {
    constructor(canvas) {
      const gl = this.gl = canvas.getContext('webgl2', { antialias: true, alpha: false, powerPreference: 'high-performance' });
      if (!gl) throw new Error('WebGL2 indisponible');
      this.canvas = canvas; this.meshes = []; this.rects = new Float32Array(RECTS * 4); this.tones = new Float32Array(RECTS * 4);
      this.build();
    }
    build() {
      const gl = this.gl;
      this.main = this.program(VERTEX, FRAGMENT); this.depth = this.program(DEPTH_V, DEPTH_F); this.ground = this.program(GROUND_V, GROUND_F);
      this.quad = gl.createVertexArray(); gl.bindVertexArray(this.quad);
      const b = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, b);
      gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 1, -1, -1, 1, 1, 1]), gl.STATIC_DRAW);
      gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0); gl.bindVertexArray(null);
      this.shadow = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, this.shadow);
      gl.texStorage2D(gl.TEXTURE_2D, 1, gl.DEPTH_COMPONENT24, 2048, 2048);
      for (const [k, v] of [[gl.TEXTURE_COMPARE_MODE, gl.COMPARE_REF_TO_TEXTURE], [gl.TEXTURE_COMPARE_FUNC, gl.LEQUAL], [gl.TEXTURE_MIN_FILTER, gl.LINEAR], [gl.TEXTURE_MAG_FILTER, gl.LINEAR],
        [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]]) gl.texParameteri(gl.TEXTURE_2D, k, v);
      this.fbo = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, this.fbo);
      gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.TEXTURE_2D, this.shadow, 0); gl.drawBuffers([gl.NONE]);
      gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.enable(gl.DEPTH_TEST);
    }
    program(v, f) {
      const gl = this.gl, p = gl.createProgram();
      for (const [t, src] of [[gl.VERTEX_SHADER, v], [gl.FRAGMENT_SHADER, f]]) {
        const s = gl.createShader(t); gl.shaderSource(s, src); gl.compileShader(s);
        if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(s) || 'shader');
        gl.attachShader(p, s);
      }
      gl.linkProgram(p);
      if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(p) || 'programme');
      const u = {};
      for (let i = gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS) - 1; i >= 0; i--) { const n = gl.getActiveUniform(p, i).name; u[n.replace('[0]', '')] = gl.getUniformLocation(p, n); }
      return { p, u };
    }
    mesh(data) {
      const gl = this.gl, m = { count: data.length / 10, data: new Float32Array(16 * 16), n: 0, vao: gl.createVertexArray(), ib: gl.createBuffer(), shadow: true };
      gl.bindVertexArray(m.vao);
      const b = m.vb = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, b); gl.bufferData(gl.ARRAY_BUFFER, data, gl.STATIC_DRAW);
      [[0, 3, 0], [1, 3, 12], [2, 4, 24]].forEach(([l, n, o]) => { gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l, n, gl.FLOAT, false, 40, o); });
      gl.bindBuffer(gl.ARRAY_BUFFER, m.ib);
      for (let k = 0; k < 4; k++) { gl.enableVertexAttribArray(3 + k); gl.vertexAttribPointer(3 + k, 4, gl.FLOAT, false, 64, k * 16); gl.vertexAttribDivisor(3 + k, 1); }
      gl.bindVertexArray(null); this.meshes.push(m);
      return m;
    }
    free(m) { const gl = this.gl; gl.deleteBuffer(m.vb); gl.deleteBuffer(m.ib); gl.deleteVertexArray(m.vao); this.meshes.splice(this.meshes.indexOf(m), 1); }
    add(m, M, r = 1, g = 1, b = 1, flash = 0) {
      if (m.n * 16 >= m.data.length) { const d = new Float32Array(m.data.length * 2); d.set(m.data); m.data = d; }
      const o = m.n++ * 16, d = m.data;
      for (let k = 0; k < 12; k++) d[o + k] = M[k];
      d[o + 12] = r; d[o + 13] = g; d[o + 14] = b; d[o + 15] = flash;
    }

    // cam : { r, u, f, x, y, z, w, h } — axes de l'écran, centre visé, demi-dimensions en mètres.
    render(cam, floor, time, shadows) {
      const gl = this.gl, W = this.canvas.width, H = this.canvas.height, FAR = 150;
      const view = ortho(cam.r, cam.u, cam.f, [cam.x, 0, cam.z], cam.w, cam.h, FAR);
      const f = LIGHT.map(v => -v), r0 = [f[2], 0, -f[0]], l = Math.hypot(...r0), r = r0.map(v => v / l), u = [f[1] * r[2] - f[2] * r[1], f[2] * r[0] - f[0] * r[2], f[0] * r[1] - f[1] * r[0]];
      const size = Math.min(75, Math.hypot(cam.w, cam.h / 0.72) * 1.02 + 4), step = size * 2 / 2048, dot = (a, x, z) => a[0] * x + a[2] * z;
      const cr = Math.round(dot(r, cam.x, cam.z) / step) * step, cu = Math.round(dot(u, cam.x, cam.z) / step) * step;   // aligné au pixel : l'ombre ne scintille pas
      const sun = ortho(r, u, f, [r[0] * cr + u[0] * cu, r[1] * cr + u[1] * cu, r[2] * cr + u[2] * cu], size, size, 150);
      for (const m of this.meshes) if (m.n) { gl.bindBuffer(gl.ARRAY_BUFFER, m.ib); gl.bufferData(gl.ARRAY_BUFFER, m.data.subarray(0, m.n * 16), gl.DYNAMIC_DRAW); }

      gl.bindFramebuffer(gl.FRAMEBUFFER, this.fbo); gl.viewport(0, 0, 2048, 2048); gl.clear(gl.DEPTH_BUFFER_BIT);
      if (shadows) {
        gl.useProgram(this.depth.p); gl.uniformMatrix4fv(this.depth.u.uSun, false, sun); gl.enable(gl.POLYGON_OFFSET_FILL); gl.polygonOffset(1.6, 3);
        for (const m of this.meshes) if (m.n && m.shadow) { gl.bindVertexArray(m.vao); gl.drawArraysInstanced(gl.TRIANGLES, 0, m.count, m.n); }
        gl.disable(gl.POLYGON_OFFSET_FILL);
      }
      gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.viewport(0, 0, W, H); gl.clearColor(0.55, 0.76, 0.33, 1); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
      gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, this.shadow);
      const common = p => {
        gl.useProgram(p.p); gl.uniformMatrix4fv(p.u.uView, false, view); gl.uniformMatrix4fv(p.u.uSun, false, sun); gl.uniform1i(p.u.uShadow, 0);
        if (p.u.uL) gl.uniform3fv(p.u.uL, LIGHT); if (p.u.uEye) gl.uniform3f(p.u.uEye, -cam.f[0], -cam.f[1], -cam.f[2]); if (p.u.uTime) gl.uniform1f(p.u.uTime, time);
      };
      common(this.ground);
      const g = this.ground.u, R = Math.hypot(cam.w, cam.h / 0.72) + 4;
      gl.uniform4f(g.uArea, cam.x, cam.z, R, R); gl.uniform4fv(g.uRect, this.rects); gl.uniform4fv(g.uTone, this.tones); gl.uniform1i(g.uCount, floor.count);
      gl.uniform4fv(g.uYard, floor.yard); gl.uniform1fv(g.uBays, floor.bays); gl.uniform1f(g.uPx, cam.w * 2 / W * 1.3);
      gl.bindVertexArray(this.quad); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
      common(this.main);
      for (const m of this.meshes) if (m.n) { gl.bindVertexArray(m.vao); gl.drawArraysInstanced(gl.TRIANGLES, 0, m.count, m.n); }
      gl.bindVertexArray(null);
      for (const m of this.meshes) m.n = 0;
    }
  }
  function ortho(r, u, f, c, w, h, far) {
    const d = (a) => a[0] * c[0] + a[1] * c[1] + a[2] * c[2];
    return new Float32Array([r[0] / w, u[0] / h, f[0] / far, 0, r[1] / w, u[1] / h, f[1] / far, 0, r[2] / w, u[2] / h, f[2] / far, 0, -d(r) / w, -d(u) / h, -d(f) / far, 1]);
  }
  Object.assign(TF, { Scene, mat, mul, RECTS });
})(globalThis.TF = globalThis.TF || {});
