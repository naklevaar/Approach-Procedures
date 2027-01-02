// scratch/verify_base_sweep.js
const X0 = 571.8;
const Z_VOR = -1769.1;
const R_base = 55.0;
const thetaDeg = 15.0;

function degToRad(deg) { return deg * Math.PI / 180; }

let theta = degToRad(thetaDeg);
let L = R_base * (1 + Math.cos(theta)) / Math.sin(theta);

let P_turn = {
    x: X0 - L * Math.sin(theta),
    z: Z_VOR - L * Math.cos(theta)
};

let C = {
    x: P_turn.x + R_base * Math.cos(theta),
    z: P_turn.z - R_base * Math.sin(theta)
};

console.log("C.x:", C.x, "expected:", X0 - R_base);

// Angle of P_turn from C:
let startAngleRad = Math.atan2(P_turn.z - C.z, P_turn.x - C.x);
let startAngleDeg = startAngleRad * 180 / Math.PI;
console.log("Start angle of P_turn from C:", startAngleDeg, "deg");

// We want to roll out at angle 0 deg (or 360 deg):
// From startAngleDeg (which is -165 deg or 195 deg):
// If start is -165 deg, sweeping UP to 0 deg:
// 0 - (-165) = 165 deg? Wait!
// Let's check: total turn is 180 + theta = 180 + 15 = 195 deg!
// What is startAngleDeg?
// atan2(sin(-15), -cos(15)) = atan2(-0.2588, -0.9659) = -165 deg!
// If sweeping from -165 deg:
// Wait, -165 deg to 0 deg is only 165 deg! Why?
// Because heading at P_turn is -cos(15) in Z, -sin(15) in X.
// Heading angle is 270 - 15 = 255 deg (or -105 deg).
// Right normal is -15 deg or 165 deg?
// Let's check the vector from C to P_turn:
// P_turn - C = (-R*cos(theta), +R*sin(theta))!
// -cos(15) is negative (-0.9659), sin(15) is positive (+0.2588).
// atan2(+0.2588, -0.9659) = +165 deg!
// YES! +165 deg!
// If we sweep from +165 deg DOWN to 0 deg, that's only 165 deg.
// BUT we want to turn 195 deg!
// So from +165 deg sweeping UP to 360 deg:
// 360 - 165 = 195 deg!
// At 360 deg: cos(360) = 1, sin(360) = 0!
// Tangent at 360 deg for counter-clockwise sweep (increasing angle):
// (-sin(360), cos(360)) = (0, 1) = +Z!
// Rolls out tangent heading North (+Z)!
console.log("Start angle is 165 deg. Sweep is from 165 deg to 360 deg (195 deg sweep)!");
