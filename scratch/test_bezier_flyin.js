const X0 = 581.8;
const Y = 100.0;
const Z_vor = -1769.1;

// Method A: Cubic Bezier
// P0: off-screen to the right and north
const P0 = { x: X0 + 350.0, y: Y, z: Z_vor + 550.0 };
// P1: control point continuing from entry angle
const P1 = { x: X0 + 200.0, y: Y, z: Z_vor + 300.0 };
// P2: control point aligned along centerline to guarantee tangent is (0, 0, -1)
const P2 = { x: X0, y: Y, z: Z_vor + 150.0 };
// P3: end point at VOR
const P3 = { x: X0, y: Y, z: Z_vor };

function evalCubicBezier(p0, p1, p2, p3, t) {
  const u = 1 - t;
  const tt = t * t;
  const uu = u * u;
  const uuu = uu * u;
  const ttt = tt * t;
  return {
    x: uuu * p0.x + 3 * uu * t * p1.x + 3 * u * tt * p2.x + ttt * p3.x,
    y: Y,
    z: uuu * p0.z + 3 * uu * t * p1.z + 3 * u * tt * p2.z + ttt * p3.z
  };
}

console.log("=== CUBIC BEZIER CURVE FLY-IN ===");
const pts = [];
for (let i = 0; i <= 10; i++) {
  const t = i / 10;
  const pt = evalCubicBezier(P0, P1, P2, P3, t);
  pts.push(pt);
}
pts.forEach((p, idx) => {
  console.log(`t=${(idx/10).toFixed(1)}: (${p.x.toFixed(1)}, ${p.z.toFixed(1)})`);
});

// Check tangent at end (between t=0.9 and t=1.0)
const lastDir = {
  x: pts[10].x - pts[9].x,
  z: pts[10].z - pts[9].z
};
const len = Math.hypot(lastDir.x, lastDir.z);
console.log("Tangent at end:", { x: (lastDir.x/len).toFixed(4), z: (lastDir.z/len).toFixed(4) });
