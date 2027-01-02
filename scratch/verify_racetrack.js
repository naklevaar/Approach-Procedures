// scratch/verify_racetrack.js
const X0 = 571.8;
const Z_VOR = -1769.1;
const Z_TURN = -2200.0;
const R_RACE = 50.0;

function degToRad(deg) { return deg * Math.PI / 180; }

console.log("=== TESTING RACETRACK ===");
let C1 = { x: X0 + R_RACE, z: Z_VOR };
let P_out_start = { x: C1.x + R_RACE * Math.cos(degToRad(180)), z: C1.z + R_RACE * Math.sin(degToRad(180)) };
let P_out_end = { x: C1.x + R_RACE * Math.cos(degToRad(0)), z: C1.z + R_RACE * Math.sin(degToRad(0)) };
console.log("Turn 1 Start (at VOR):", P_out_start);
console.log("Turn 1 End (outbound leg start):", P_out_end);

let C2 = { x: X0 + R_RACE, z: Z_TURN };
let P_in_turn_start = { x: C2.x + R_RACE * Math.cos(degToRad(0)), z: C2.z + R_RACE * Math.sin(degToRad(0)) };
let P_in_turn_end = { x: C2.x + R_RACE * Math.cos(degToRad(-180)), z: C2.z + R_RACE * Math.sin(degToRad(-180)) };
console.log("Turn 2 Start:", P_in_turn_start);
console.log("Turn 2 End (centerline rollout):", P_in_turn_end);
console.log("Rollout X error:", Math.abs(P_in_turn_end.x - X0));
console.log("Inbound to VOR at:", { x: X0, z: Z_VOR });
