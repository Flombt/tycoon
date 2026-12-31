// Petit moteur WebGL2 : maillages instanciés, ombre portée, ciel calculé, halos. Aucune dépendance.
(function (g) {
  const O = g.O;
  const LIGHT = [-.52, 1, -.5], n = Math.hypot(...LIGHT); O.LIGHT = LIGHT.map(v => v / n);

  const COMMON = `#version 300 es
precision highp float; precision highp int;
float hash(vec2 p){ p=fract(p*vec2(123.34,456.21)); p+=dot(p,p+45.32); return fract(p.x*p.y); }
`;
  const VS = COMMON + `
layout(location=0) in vec3 aPos; layout(location=1) in vec3 aNor; layout(location=2) in vec3 aCol; layout(location=3) in float aMat;
layout(location=4) in vec4 r0; layout(location=5) in vec4 r1; layout(location=6) in vec4 r2; layout(location=7) in vec4 aTint;
uniform mat4 uView, uSun;
out vec3 vPos, vNor, vCol; out float vMat; out vec4 vTint; out vec4 vSun;
void main(){
  vec4 p=vec4(aPos,1.); vec3 w=vec3(dot(r0,p),dot(r1,p),dot(r2,p));
  vPos=w; vNor=vec3(dot(r0.xyz,aNor),dot(r1.xyz,aNor),dot(r2.xyz,aNor)); vCol=aCol; vMat=aMat; vTint=aTint;
  vSun=uSun*vec4(w+vNor*.03,1.); gl_Position=uView*vec4(w,1.);
}`;
  // matière : 0..1 brillance, >1 lumière propre, -1 sol, -2 tapis (couleur = distance, travers, sens), -3 bord lumineux
  const FS = COMMON + `
in vec3 vPos, vNor, vCol; in float vMat; in vec4 vTint; in vec4 vSun;
uniform vec3 uLight, uEye, uGlow, uSky; uniform float uTime, uAlpha, uMove; uniform highp sampler2DShadow uShadow;
out vec4 color;
float shade(){
  vec3 q=vSun.xyz*.5+.5; if(q.x<.01||q.x>.99||q.y<.01||q.y>.99||q.z>1.) return 1.;
  float s=0., t=1./2048.; q.z-=.0012;
  for(int i=-1;i<=1;i++) for(int j=-1;j<=1;j++) s+=texture(uShadow,q+vec3(float(i)*t,float(j)*t,0.)*1.15);
  return s/9.;
}
float line(float v,float w){ float d=abs(fract(v+.5)-.5), a=fwidth(v); return 1.-smoothstep(w,w+a*1.4,d); }
void main(){
  vec3 N=normalize(vNor), V=-uEye, base=vCol, glow=vec3(0.); float gloss=clamp(vMat,0.,1.), alpha=uAlpha;
  if(dot(N,V)<0.) N=-N;
  if(vMat<-2.5){ base=uGlow*.25; glow=uGlow*1.5; }
  else if(vMat<-1.5){
    float s=vCol.r-uTime*vCol.b*uMove, x=vCol.g;
    base=vec3(.045,.055,.075);
    float rib=line(s*3.2,.06); base*=1.-.35*rib;
    float chev=fract((s+abs(x)*.45)/2.1); float a=fwidth(s)/2.1;
    base=mix(base,vec3(.95,.55,.06),(smoothstep(.0,a,chev)-smoothstep(.1,.1+a,chev))*step(abs(x),.42)*.85); gloss=.25;
  } else if(vMat<-.5){
    // sol : grandes dalles, usure légère, bandes peintes transmises par la couleur
    vec2 p=vPos.xz; vec2 c=floor(p/2.); float r=hash(c+3.);
    base=mix(vec3(.265,.305,.385),vec3(.32,.355,.425),r);
    if(r>.93) base*=.86;
    float seam=max(line(p.x/2.,.008),line(p.y/2.,.008)); base*=1.-.22*seam;
    vec2 b=abs(fract(p/2.)-.5)*2.; float bolt=1.-smoothstep(.0,.05,abs(length(b-vec2(.88))-.03)); base*=1.-.18*bolt;
    float edge=vCol.r; base=mix(base,base*.78,smoothstep(.95,.25,edge)*.75);
    float rim=smoothstep(.36,.42,edge)-smoothstep(.62,.68,edge); float hz=step(.5,fract((p.x+p.y)*.55));
    base=mix(base,mix(vec3(.13,.15,.2),vec3(.92,.48,.05),hz),rim*.8); gloss=.18;
  } else if(vMat>1.) glow=vCol*(vMat-1.);
  base*=vTint.rgb;
  float l=dot(N,uLight), sh=l>0.?shade():0., d=max(l,0.)*sh;
  vec3 amb=mix(vec3(.17,.17,.25),uSky,N.y*.5+.5);
  float ao=mix(.72,1.,smoothstep(0.,1.1,vPos.y+(vMat<-.5?2.:0.)));
  vec3 lit=base*(amb*ao+vec3(1.22,1.1,.93)*d);
  vec3 H=normalize(uLight+V); lit+=vec3(1.,.95,.85)*pow(max(dot(N,H),0.),mix(12.,70.,gloss))*gloss*.75*sh;
  float rim=pow(1.-max(dot(N,V),0.),3.); lit+=uGlow*rim*.14*(1.-gloss*.4);
  lit+=glow+vTint.a*(vTint.rgb*.5+.5);
  if(uAlpha<1.){ alpha=mix(uAlpha,.85,rim); lit+=vec3(.5,.7,.8)*rim*.4; }
  lit=lit/(1.+max(max(lit.r,lit.g),lit.b)*.16)*1.05;
  color=vec4(pow(max(lit,0.),vec3(.4545)),alpha);
}`;
  const VSHADOW = COMMON + `
layout(location=0) in vec3 aPos; layout(location=4) in vec4 r0; layout(location=5) in vec4 r1; layout(location=6) in vec4 r2;
uniform mat4 uSun;
void main(){ vec4 p=vec4(aPos,1.); vec3 w=vec3(dot(r0,p),dot(r1,p),dot(r2,p)); gl_Position=uSun*vec4(w,1.); }`;
  const VQUAD = COMMON + `out vec2 uv; void main(){ uv=vec2(gl_VertexID&1,gl_VertexID>>1)*2.; gl_Position=vec4(uv*2.-1.,1.,1.); }`;

  // La planète sous la station. uDirt : 1 = orbite encombrée, 0 = ciel rendu.
  const SKY = COMMON + `
in vec2 uv; uniform vec2 uSize, uPan; uniform float uTime, uDirt, uZoom; uniform vec3 uSea, uLand, uCloud, uAir, uDeep; out vec4 color;
float h3(vec3 p){ p=fract(p*.3183099+.1); p*=17.; return fract(p.x*p.y*p.z*(p.x+p.y+p.z)); }
float noise(vec3 x){ vec3 i=floor(x), f=fract(x); f=f*f*(3.-2.*f);
  return mix(mix(mix(h3(i),h3(i+vec3(1,0,0)),f.x),mix(h3(i+vec3(0,1,0)),h3(i+vec3(1,1,0)),f.x),f.y),mix(mix(h3(i+vec3(0,0,1)),h3(i+vec3(1,0,1)),f.x),mix(h3(i+vec3(0,1,1)),h3(i+vec3(1,1,1)),f.x),f.y),f.z); }
float fbm(vec3 p){ float a=.5, s=0.; for(int i=0;i<5;i++){ s+=a*noise(p); p=p*2.03+7.1; a*=.5; } return s; }
void main(){
  vec2 p=(uv*uSize-uSize*.5)/min(uSize.x,uSize.y); p=p*uZoom+uPan;
  vec2 c=vec2(-.42,-.62); float R=1.42; vec2 q=(p-c)/R; float d=length(q);
  vec3 sun=normalize(vec3(.75,.55,.42)); vec3 col=vec3(0.); float cover=0.;
  if(d<1.){
    vec3 n=vec3(q,sqrt(1.-d*d)); float a=uTime*.006, ca=cos(a), sa=sin(a);
    vec3 m=vec3(n.x*ca+n.z*sa,n.y*.94-n.z*.34*ca,-n.x*sa+n.z*ca);
    float h=fbm(m*2.1+1.7), e=smoothstep(.50,.56,h);
    vec3 sea=mix(uDeep,uSea,smoothstep(.3,.52,h)); vec3 land=mix(uLand,uLand*vec3(1.35,1.2,.9),smoothstep(.56,.72,h)); land=mix(land,vec3(.92),smoothstep(.72,.9,abs(m.y)+h*.2));
    vec3 s=mix(sea,land,e);
    float cl=fbm(m*vec3(3.,5.2,3.)+vec3(uTime*.008,3.,0.)+fbm(m*4.)*.7); cl=smoothstep(.52,.78,cl); s=mix(s,uCloud,cl*.88);
    float day=dot(n,sun), lit=smoothstep(-.18,.55,day);
    s*=mix(.1,1.12,lit); if(e<.5) s+=vec3(1.,.85,.6)*pow(max(dot(reflect(-sun,n),vec3(0.,0.,1.)),0.),22.)*.1*(1.-cl);
    float city=step(.74,noise(m*46.))*e*(1.-cl)*smoothstep(.12,-.12,day); s+=vec3(1.,.66,.25)*city*.5;
    // brume de débris : ce que l'usine fait disparaître
    float muck=fbm(m*vec3(2.6,7.,2.6)+vec3(uTime*.014,0.,4.)); float veil=uDirt*(.42+.5*smoothstep(.35,.7,muck));
    s=mix(s,vec3(.36,.29,.27)*(.25+.85*lit),clamp(veil,0.,.9));
    float air=pow(1.-n.z,2.6); s=mix(s,mix(uAir,vec3(.6,.42,.32),uDirt*.65)*(.18+lit),air*.85);
    col=s; cover=1.;
  }
  float halo=exp(-max(d-1.,0.)*R*8.5); float side=smoothstep(-.7,.8,dot(normalize(q),normalize(sun.xy)));
  col+=mix(uAir,vec3(.62,.42,.3),uDirt*.65)*halo*(1.-cover)*(.16+.85*side);
  float neb=fbm(vec3(p*1.3,2.)); vec3 deep=mix(vec3(.018,.028,.075),vec3(.075,.05,.15),smoothstep(.35,.75,neb));
  col+=deep*(1.-cover);
  color=vec4(pow(col,vec3(.4545)),1.-cover*.999-halo*.6*(1.-cover));
}`;
  const COMPOSE = COMMON + `
in vec2 uv; uniform sampler2D uTex; uniform vec2 uSize, uPan; uniform float uTime, uZoom, uRatio; out vec4 color;
void main(){ vec4 c=texture(uTex,uv); vec2 p=(uv*uSize-uSize*.5)/uRatio/uZoom+uPan*min(uSize.x,uSize.y)/uRatio*.9; float s=0.;
  for(int k=0;k<2;k++){ float g=k==0?34.:78.; vec2 i=floor(p/g), f=p-i*g; float h=hash(i+float(k)*17.); vec2 o=vec2(hash(i+1.7),hash(i+9.1))*.8+.1; float r=k==0?.75:1.35;
    s+=step(.35,h)*smoothstep(r,0.,length(f-o*g))*(.35+.65*h)*(.75+.25*sin(uTime*(.6+h*2.)+h*40.)); }
  color=vec4(c.rgb+s*c.a*vec3(.95,.97,1.),1.); }`;
  const VSPRITE = COMMON + `
layout(location=0) in vec4 aAt; layout(location=1) in vec4 aCol; uniform mat4 uView; uniform vec2 uScale; out vec2 q; out vec4 vCol;
void main(){ q=vec2(gl_VertexID&1,gl_VertexID>>1)*2.-1.; vCol=aCol; vec4 p=uView*vec4(aAt.xyz,1.); p.xy+=q*abs(aAt.w)*uScale; gl_Position=p; }`;
  const FSPRITE = COMMON + `in vec2 q; in vec4 vCol; out vec4 color; void main(){ float d=1.-dot(q,q); if(d<0.) discard; float a=vCol.a<0.?smoothstep(0.,.5,d):d*d; float k=abs(vCol.a); color=vec4(vCol.rgb*a*k,vCol.a<0.?a*k:0.); }`;

  class Mesh {
    constructor(gl, kit) {
      this.gl = gl; this.n = kit.i.length; this.count = 0; this.data = new Float32Array(16 * 8); this.alpha = kit.alpha || 1; this.flat = kit.flat;
      this.box = kit.box ? kit.box() : null;
      this.vao = gl.createVertexArray(); gl.bindVertexArray(this.vao);
      this.vb = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, this.vb); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(kit.v), gl.STATIC_DRAW);
      [[0, 3, 0], [1, 3, 12], [2, 3, 24], [3, 1, 36]].forEach(([a, k, o]) => { gl.enableVertexAttribArray(a); gl.vertexAttribPointer(a, k, gl.FLOAT, false, 40, o); });
      this.ib = gl.createBuffer(); gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, this.ib); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint32Array(kit.i), gl.STATIC_DRAW);
      this.inst = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, this.inst);
      for (let k = 0; k < 4; k++) { gl.enableVertexAttribArray(4 + k); gl.vertexAttribPointer(4 + k, 4, gl.FLOAT, false, 64, 16 * k); gl.vertexAttribDivisor(4 + k, 1); }
      gl.bindVertexArray(null);
    }
    // m : 12 nombres (trois lignes), teinte et éclat facultatifs
    push(m, r = 1, gr = 1, b = 1, e = 0) {
      const at = this.count++ * 16;
      if (at >= this.data.length) { const d = new Float32Array(this.data.length * 2); d.set(this.data); this.data = d; }
      const d = this.data; for (let k = 0; k < 12; k++) d[at + k] = m[k];
      d[at + 12] = r; d[at + 13] = gr; d[at + 14] = b; d[at + 15] = e;
    }
    free() { const gl = this.gl; gl.deleteVertexArray(this.vao); [this.vb, this.ib, this.inst].forEach(b => gl.deleteBuffer(b)); }
  }

  O.Stage = class {
    constructor(canvas) {
      this.canvas = canvas;
      const gl = this.gl = canvas.getContext('webgl2', { antialias: true, alpha: false, powerPreference: 'high-performance' });
      if (!gl) throw new Error('webgl2');
      this.meshes = new Set(); this.queue = [];
      this.main = this.program(VS, FS); this.shadow = this.program(VSHADOW, COMMON + 'void main(){}');
      this.sky = this.program(VQUAD, SKY); this.compose = this.program(VQUAD, COMPOSE); this.sprite = this.program(VSPRITE, FSPRITE);
      this.empty = gl.createVertexArray();
      this.depth = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, this.depth);
      gl.texStorage2D(gl.TEXTURE_2D, 1, gl.DEPTH_COMPONENT24, 2048, 2048);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_COMPARE_MODE, gl.COMPARE_REF_TO_TEXTURE); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_COMPARE_FUNC, gl.LEQUAL);
      for (const p of [gl.TEXTURE_MIN_FILTER, gl.TEXTURE_MAG_FILTER]) gl.texParameteri(gl.TEXTURE_2D, p, gl.LINEAR);
      for (const p of [gl.TEXTURE_WRAP_S, gl.TEXTURE_WRAP_T]) gl.texParameteri(gl.TEXTURE_2D, p, gl.CLAMP_TO_EDGE);
      this.sfb = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, this.sfb); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.TEXTURE_2D, this.depth, 0);
      gl.drawBuffers([gl.NONE]); gl.readBuffer(gl.NONE);
      this.dome = this.target(8, 8);
      this.sp = new Float32Array(8 * 1200); this.spn = 0; this.spb = gl.createBuffer(); this.spv = gl.createVertexArray();
      gl.bindVertexArray(this.spv); gl.bindBuffer(gl.ARRAY_BUFFER, this.spb); gl.bufferData(gl.ARRAY_BUFFER, this.sp.byteLength, gl.DYNAMIC_DRAW);
      for (let k = 0; k < 2; k++) { gl.enableVertexAttribArray(k); gl.vertexAttribPointer(k, 4, gl.FLOAT, false, 32, 16 * k); gl.vertexAttribDivisor(k, 1); }
      gl.bindVertexArray(null); gl.bindFramebuffer(gl.FRAMEBUFFER, null);
      this.view = new Float32Array(16); this.sun = new Float32Array(16);
    }
    program(vs, fs) {
      const gl = this.gl, p = gl.createProgram();
      for (const [t, s] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) {
        const h = gl.createShader(t); gl.shaderSource(h, s); gl.compileShader(h);
        if (!gl.getShaderParameter(h, gl.COMPILE_STATUS) && !gl.isContextLost()) throw new Error(gl.getShaderInfoLog(h));
        gl.attachShader(p, h);
      }
      gl.linkProgram(p); if (!gl.getProgramParameter(p, gl.LINK_STATUS) && !gl.isContextLost()) throw new Error(gl.getProgramInfoLog(p));
      const u = { p }; for (let i = gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS) - 1; i >= 0; i--) { const n = gl.getActiveUniform(p, i).name; u[n] = gl.getUniformLocation(p, n); }
      return u;
    }
    target(w, h, depth) {
      const gl = this.gl, t = { w, h, tex: gl.createTexture(), fb: gl.createFramebuffer() };
      gl.bindTexture(gl.TEXTURE_2D, t.tex); gl.texStorage2D(gl.TEXTURE_2D, 1, gl.RGBA8, w, h);
      for (const p of [gl.TEXTURE_MIN_FILTER, gl.TEXTURE_MAG_FILTER]) gl.texParameteri(gl.TEXTURE_2D, p, gl.LINEAR);
      for (const p of [gl.TEXTURE_WRAP_S, gl.TEXTURE_WRAP_T]) gl.texParameteri(gl.TEXTURE_2D, p, gl.CLAMP_TO_EDGE);
      gl.bindFramebuffer(gl.FRAMEBUFFER, t.fb); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, t.tex, 0);
      if (depth) { t.rb = gl.createRenderbuffer(); gl.bindRenderbuffer(gl.RENDERBUFFER, t.rb); gl.renderbufferStorage(gl.RENDERBUFFER, gl.DEPTH_COMPONENT24, w, h); gl.framebufferRenderbuffer(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.RENDERBUFFER, t.rb); }
      gl.bindFramebuffer(gl.FRAMEBUFFER, null);
      return t;
    }
    drop(t) { const gl = this.gl; gl.deleteTexture(t.tex); gl.deleteFramebuffer(t.fb); if (t.rb) gl.deleteRenderbuffer(t.rb); }
    mesh(kit) { const m = new Mesh(this.gl, kit); this.meshes.add(m); return m; }
    forget(m) { if (m && this.meshes.delete(m)) m.free(); }
    // halo additif, ou fumée opaque si l'opacité est négative
    glow(x, y, z, size, r, gr, b, a) { if (this.spn >= 1200) return; const d = this.sp, i = this.spn++ * 8; d[i] = x; d[i + 1] = y; d[i + 2] = z; d[i + 3] = size; d[i + 4] = r; d[i + 5] = gr; d[i + 6] = b; d[i + 7] = a; }

    size(w, h, ratio) {
      const c = this.canvas, W = Math.max(1, Math.round(w * ratio)), H = Math.max(1, Math.round(h * ratio));
      this.ratio = ratio;
      if (c.width === W && c.height === H) return;
      c.width = W; c.height = H; this.drop(this.dome); this.dome = this.target(Math.max(8, Math.round(w * .6)), Math.max(8, Math.round(h * .6)));
    }
    basis(cam) {
      const p = cam.pitch, a = cam.yaw, sp = Math.sin(p), cp = Math.cos(p), sa = Math.sin(a), ca = Math.cos(a);
      return { R: [ca, 0, sa], U: [-sa * sp, cp, ca * sp], F: [-sa * cp, -sp, ca * cp] };
    }
    ortho(out, R, U, F, c, hw, hh, near, far) {
      const k = 2 / (far - near), dot = v => v[0] * c[0] + v[1] * c[1] + v[2] * c[2];
      for (let i = 0; i < 3; i++) { out[i * 4] = R[i] / hw; out[i * 4 + 1] = U[i] / hh; out[i * 4 + 2] = F[i] * k; out[i * 4 + 3] = 0; }
      out[12] = -dot(R) / hw; out[13] = -dot(U) / hh; out[14] = -dot(F) * k - (far + near) / (far - near); out[15] = 1;
      return out;
    }
    light(center, reach) {
      const L = O.LIGHT, F = L.map(v => -v), s = Math.hypot(L[0], L[2]), R = [L[2] / s, 0, -L[0] / s], U = [F[1] * R[2] - F[2] * R[1], F[2] * R[0] - F[0] * R[2], F[0] * R[1] - F[1] * R[0]];
      if (U[1] < 0) for (let i = 0; i < 3; i++) U[i] = -U[i];
      // calé sur le grain de l'ombre : elle ne scintille pas quand la vue glisse
      const grain = reach * 2 / 2048, snap = v => { const d = v[0] * center[0] + v[1] * center[1] + v[2] * center[2]; return Math.round(d / grain) * grain - d; };
      const a = snap(R), b = snap(U), c = [0, 1, 2].map(i => center[i] + R[i] * a + U[i] * b);
      this.ortho(this.sun, R, U, F, c, reach, reach, -90, 90);
    }
    pass(u, glass) {
      const gl = this.gl;
      for (const m of this.meshes) {
        if (!m.count || (glass === null ? m.alpha < 1 || m.flat : (m.alpha < 1) !== glass)) continue;
        gl.bindVertexArray(m.vao);
        if (glass === true) gl.uniform1f(u.uAlpha, m.alpha);
        gl.drawElementsInstanced(gl.TRIANGLES, m.n, gl.UNSIGNED_INT, 0, m.count);
      }
    }
    upload() {
      const gl = this.gl;
      for (const m of this.meshes) if (m.count) { gl.bindBuffer(gl.ARRAY_BUFFER, m.inst); gl.bufferData(gl.ARRAY_BUFFER, m.data.subarray(0, m.count * 16), gl.DYNAMIC_DRAW); }
    }
    scene(cam, look, time, move) {
      const gl = this.gl, u = this.main, F = this.basis(cam).F;
      gl.useProgram(u.p); gl.uniformMatrix4fv(u.uView, false, this.view); gl.uniformMatrix4fv(u.uSun, false, this.sun);
      gl.uniform3fv(u.uLight, O.LIGHT); gl.uniform3fv(u.uEye, F); gl.uniform3fv(u.uGlow, look.glow); gl.uniform3fv(u.uSky, look.ambient);
      gl.uniform1f(u.uTime, look.belt || 0); gl.uniform1f(u.uMove, move); gl.uniform1f(u.uAlpha, 1); gl.uniform1i(u.uShadow, 0);
      gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, this.depth);
      gl.enable(gl.DEPTH_TEST); gl.disable(gl.BLEND); gl.depthMask(true); this.pass(u, false);
      gl.enable(gl.BLEND); gl.blendFunc(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA); gl.depthMask(false); this.pass(u, true);
    }
    shadows() {
      const gl = this.gl;
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.sfb); gl.viewport(0, 0, 2048, 2048); gl.depthMask(true); gl.enable(gl.DEPTH_TEST); gl.disable(gl.BLEND); gl.clear(gl.DEPTH_BUFFER_BIT);
      gl.enable(gl.POLYGON_OFFSET_FILL); gl.polygonOffset(1.5, 3);
      gl.useProgram(this.shadow.p); gl.uniformMatrix4fv(this.shadow.uSun, false, this.sun); this.pass(this.shadow, null);
      gl.disable(gl.POLYGON_OFFSET_FILL);
    }
    render(cam, look, time, move) {
      const gl = this.gl, c = this.canvas, { R, U, F } = this.basis(cam), aspect = c.width / c.height, hh = cam.half, hw = hh * aspect;
      this.ortho(this.view, R, U, F, cam.at, hw, hh, -120, 160);
      // l'ombre couvre ce qui est visible au sol
      this.light([cam.at[0], 0, cam.at[2]], Math.min(62, Math.hypot(hw, hh / Math.sin(cam.pitch)) + 3));
      this.upload(); this.shadows();
      gl.disable(gl.DEPTH_TEST); gl.disable(gl.BLEND); gl.bindVertexArray(this.empty);
      const d = this.dome, pan = [cam.at[0] * .0085 - cam.sky, cam.at[2] * .0085], zoom = .82 + cam.half * .0115;
      gl.bindFramebuffer(gl.FRAMEBUFFER, d.fb); gl.viewport(0, 0, d.w, d.h);
      let u = this.sky; gl.useProgram(u.p); gl.uniform2f(u.uSize, d.w, d.h); gl.uniform2fv(u.uPan, pan); gl.uniform1f(u.uTime, time); gl.uniform1f(u.uDirt, look.dirt); gl.uniform1f(u.uZoom, zoom);
      for (const k of ['sea', 'land', 'cloud', 'air', 'deep']) gl.uniform3fv(u['u' + k[0].toUpperCase() + k.slice(1)], look[k]);
      gl.drawArrays(gl.TRIANGLES, 0, 3);
      gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.viewport(0, 0, c.width, c.height); gl.depthMask(true); gl.clear(gl.DEPTH_BUFFER_BIT);
      u = this.compose; gl.useProgram(u.p); gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, d.tex); gl.uniform1i(u.uTex, 0);
      gl.uniform2f(u.uSize, c.width, c.height); gl.uniform2fv(u.uPan, pan); gl.uniform1f(u.uTime, time); gl.uniform1f(u.uZoom, 1); gl.uniform1f(u.uRatio, this.ratio); gl.drawArrays(gl.TRIANGLES, 0, 3);
      this.scene(cam, look, time, move);
      if (this.spn) {
        u = this.sprite; gl.useProgram(u.p); gl.uniformMatrix4fv(u.uView, false, this.view); gl.uniform2f(u.uScale, 1 / hw, 1 / hh);
        gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA); gl.bindVertexArray(this.spv); gl.bindBuffer(gl.ARRAY_BUFFER, this.spb); gl.bufferSubData(gl.ARRAY_BUFFER, 0, this.sp.subarray(0, this.spn * 8));
        gl.drawArraysInstanced(gl.TRIANGLE_STRIP, 0, 4, this.spn);
      }
      gl.depthMask(true); gl.bindVertexArray(null);
      this.clear();
    }
    clear() { for (const m of this.meshes) m.count = 0; this.spn = 0; }

    // Portrait d'un vrai modèle : la fiche montre toujours le niveau construit. `draw` pousse les instances.
    portrait(draw, box, look, px = 132) {
      const gl = this.gl, S = px * 2, t = this.target(S, S, true), cam = { pitch: .62, yaw: .5 };
      this.clear(); draw();
      const c = [(box[0] + box[3]) / 2, (box[1] + box[4]) / 2, (box[2] + box[5]) / 2], { R, U, F } = this.basis(cam);
      let reach = 0;
      for (let k = 0; k < 8; k++) { const p = [box[k & 1 ? 3 : 0] - c[0], box[k & 2 ? 4 : 1] - c[1], box[k & 4 ? 5 : 2] - c[2]]; for (const v of [R, U]) reach = Math.max(reach, Math.abs(v[0] * p[0] + v[1] * p[1] + v[2] * p[2])); }
      this.ortho(this.view, R, U, F, c, reach * .93, reach * .93, -60, 60); this.light(c, reach * 1.9);
      this.upload(); this.shadows();
      gl.bindFramebuffer(gl.FRAMEBUFFER, t.fb); gl.viewport(0, 0, S, S); gl.clearColor(0, 0, 0, 0); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
      this.scene(cam, look, 0, 0);
      const px4 = new Uint8Array(S * S * 4); gl.readPixels(0, 0, S, S, gl.RGBA, gl.UNSIGNED_BYTE, px4);
      gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.bindVertexArray(null); gl.depthMask(true); this.drop(t); this.clear();
      const cv = document.createElement('canvas'); cv.width = cv.height = S; const x = cv.getContext('2d'), im = x.createImageData(S, S);
      for (let y = 0; y < S; y++) im.data.set(px4.subarray((S - 1 - y) * S * 4, (S - y) * S * 4), y * S * 4);
      x.putImageData(im, 0, 0);
      return cv.toDataURL();
    }
  };
})(globalThis);
