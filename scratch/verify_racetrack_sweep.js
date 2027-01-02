// scratch/verify_racetrack_sweep.js
const X0 = 571.8;
const Z_VOR = -1769.1;
const Z_TURN = -2200.0;
const R_RACE = 50.0;

function degToRad(deg) { return deg * Math.PI / 180; }

console.log("=== VERIFYING RACETRACK SWEEP ===");
// Turn 1 (over VOR):
// Center C1 = (X0 + R_RACE, Z_VOR).
// Starts at (X0, Z_VOR) which is angle 180 deg from C1.
// We want to turn Right (clockwise) or Left (counter-clockwise)?
// Let's check: at angle 180 deg: point is (C1.x - R_RACE, C1.z) = (X0, Z_VOR).
// Tangent for counter-clockwise sweep (increasing angle): (-sin 180, cos 180) = (0, -1) = -Z (South)!
// So sweeping from 180 deg UP to 360 deg:
// At 360 deg (0 deg): point is (C1.x + R_RACE, C1.z) = (X0 + 2*R_RACE, Z_VOR).
// Tangent at 360 deg: (-sin 360, cos 360) = (0, +1) = +Z (North)!
// BUT we want to fly OUTBOUND to South (-Z)!
// So we must sweep from 180 deg DOWN to 0 deg!
// For decreasing angle (clockwise):
// Tangent is -(-sin a, cos a) = (sin a, -cos a).
// At a = 180 deg: (sin 180, -cos 180) = (0, 1) = +Z (curves north over VOR)!
// At a = 90 deg: (sin 90, -cos 90) = (1, 0) = +X (East)!
// At a = 0 deg: (sin 0, -cos 0) = (0, -1) = -Z (South)!
// YES! Sweeping from 180 deg down to 0 deg:
// Starts at (X0, Z_VOR), curves North into Z > Z_VOR, turns East (+X),
// and finishes at (X0 + 2*R_RACE, Z_VOR) heading South (-Z)!
// EXACTLY matching the existing waypoint 199097610 (Z = -1602 > -1769)!

// Outbound straight leg:
// From (X0 + 2*R_RACE, Z_VOR) to (X0 + 2*R_RACE, Z_TURN), heading South (-Z)!

// Turn 2 (inbound turn):
// Center C2 = (X0 + R_RACE, Z_TURN).
// Starts at (X0 + 2*R_RACE, Z_TURN) which is angle 0 deg from C2.
// Continues clockwise: sweep from 0 deg DOWN to -180 deg!
// Tangent for decreasing angle:
// At a = 0 deg: (sin 0, -cos 0) = (0, -1) = -Z (heading south entering turn).
// At a = -90 deg: (sin -90, -cos -90) = (-1, 0) = -X (West, towards centerline).
// At a = -180 deg: (sin -180, -cos -180) = (0, 1) = +Z (North, towards VOR)!
// Point at a = -180 deg: (C2.x - R_RACE, C2.z) = (X0, Z_TURN)!
// Tangent is pointing North (+Z) straight up the runway centerline!
console.log("Turn 1: 180 deg down to 0 deg.");
console.log("Turn 2: 0 deg down to -180 deg.");
console.log("Centerline rollout at (X0, Z_TURN) heading +Z!");
