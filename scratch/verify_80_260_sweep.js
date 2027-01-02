// scratch/verify_80_260_sweep.js
const X0 = 571.8;
const Z_TURN = -2250.0;
const R1 = 45.0;

function degToRad(deg) { return deg * Math.PI / 180; }

let cos80 = Math.cos(degToRad(80));
let sin80 = Math.sin(degToRad(80));
let R2 = R1 * (1 - cos80) / (1 + cos80);

let C1 = { x: X0 - R1, z: Z_TURN };
let P1 = { x: C1.x + R1 * Math.cos(degToRad(-80)), z: C1.z + R1 * Math.sin(degToRad(-80)) };
let C2 = { x: C1.x + (R1 + R2) * Math.cos(degToRad(-80)), z: C1.z + (R1 + R2) * Math.sin(degToRad(-80)) };

console.log("C1:", C1);
console.log("P1:", P1);
console.log("C2:", C2);
console.log("R2:", R2);

// Angle of P1 from C2:
let startAngleRad = Math.atan2(P1.z - C2.z, P1.x - C2.x);
let startAngleDeg = startAngleRad * 180 / Math.PI;
console.log("Start angle from C2:", startAngleDeg, "deg"); // 100 deg

// Since we want to end at angle 0 deg (heading North along +Z):
// At angle 0 deg from C2:
let P_end = { x: C2.x + R2 * Math.cos(0), z: C2.z + R2 * Math.sin(0) };
console.log("P_end at angle 0 deg:", P_end);
console.log("Diff from X0:", P_end.x - X0);

// We want to sweep 260 deg:
// From 100 deg down to -160 deg? Or from 100 deg UP to 360 deg?
// If we sweep from 100 deg UP to 360 deg (which is 0 deg):
// 360 - 100 = 260 deg!
// At 360 deg: cos(360) = 1, sin(360) = 0!
// Tangent at 360 deg for counter-clockwise sweep: (-sin 360, cos 360) = (0, 1) = +Z!
// Which is pointing NORTH (+Z) back towards VOR!
console.log("Sweep is from 100 deg to 360 deg (260 deg sweep)!");
