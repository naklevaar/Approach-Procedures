const X0 = 581.8;
const Y = 100.0;
const Z_vor = -1769.1;

const offsetX = 380.0;
const offsetZ = 600.0;

const P0 = { x: X0 + offsetX, y: Y, z: Z_vor + offsetZ };
const P1 = { x: X0 + offsetX * 0.58, y: Y, z: Z_vor + offsetZ * 0.58 };
const P2 = { x: X0, y: Y, z: Z_vor + offsetZ * 0.27 };
const P3 = { x: X0, y: Y, z: Z_vor };

function evalCubic(p0, p1, p2, p3, t) {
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

const N = 40;
const pts = [];
for (let i = 0; i <= N; i++) {
  pts.push(evalCubic(P0, P1, P2, P3, i / N));
}

let totalDist = 0;
for (let i = 0; i < pts.length - 1; i++) {
  totalDist += Math.hypot(pts[i+1].x - pts[i].x, pts[i+1].z - pts[i].z);
}

console.log("Total Distance:", totalDist.toFixed(2));
console.log("Start Point:", pts[0]);
console.log("Mid Point:", pts[Math.floor(N/2)]);
console.log("End Point:", pts[pts.length - 1]);

// Check tangent at end
const lastDir = {
  x: pts[pts.length - 1].x - pts[pts.length - 2].x,
  z: pts[pts.length - 1].z - pts[pts.length - 2].z
};
const headingLast = Math.atan2(lastDir.x, -lastDir.z) * 180 / Math.PI;
console.log("End segment heading from South:", headingLast.toFixed(3), "deg (dx =", lastDir.x.toFixed(4), ", dz =", lastDir.z.toFixed(4), ")");
