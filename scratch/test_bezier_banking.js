const X0 = 581.8;
const Y = 100.0;
const Z_vor = -1769.1;

const P0 = { x: X0 + 380.0, y: Y, z: Z_vor + 600.0 };
const P1 = { x: X0 + 220.0, y: Y, z: Z_vor + 350.0 };
const P2 = { x: X0, y: Y, z: Z_vor + 160.0 };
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

const steps = 30;
const pts = [];
for (let i = 0; i <= steps; i++) {
  pts.push(evalCubicBezier(P0, P1, P2, P3, i / steps));
}

let totalDist = 0;
for (let i = 0; i < pts.length - 1; i++) {
  totalDist += Math.hypot(pts[i+1].x - pts[i].x, pts[i+1].z - pts[i].z);
}
console.log("Total fly-in distance:", totalDist.toFixed(1));

for (let i = 0; i < pts.length - 1; i++) {
  const dir = {
    x: pts[i+1].x - pts[i].x,
    z: pts[i+1].z - pts[i].z
  };
  const dlen = Math.hypot(dir.x, dir.z);
  const headingDeg = Math.atan2(dir.x, -dir.z) * 180 / Math.PI;
  if (i % 5 === 0 || i === pts.length - 2) {
    console.log(`step ${i}: pos=(${pts[i].x.toFixed(1)}, ${pts[i].z.toFixed(1)}), heading=${headingDeg.toFixed(1)} deg from South`);
  }
}
console.log(`Final point: (${pts[pts.length - 1].x.toFixed(1)}, ${pts[pts.length - 1].z.toFixed(1)})`);
