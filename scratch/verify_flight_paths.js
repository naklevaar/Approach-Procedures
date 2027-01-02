// scratch/verify_flight_paths.js
const X0 = 571.8;
const Y0 = 20.0;
const Z_VOR = -1769.1;
const Z_TURN = -2250.0;

function degToRad(deg) { return deg * Math.PI / 180; }

console.log("=========================================");
console.log("ICAO PROCEDURE TURNS GEOMETRY VALIDATION");
console.log("=========================================");

// Procedure 1: 45 / 180 Procedure Turn
function testProc1(R = 38, L1 = 110) {
    console.log("\n--- PROCEDURE 1: 45 / 180 Turn ---");
    let C1 = { x: X0 - R, z: Z_TURN };
    let P1 = { x: C1.x + R * Math.cos(degToRad(-45)), z: C1.z + R * Math.sin(degToRad(-45)) };
    let dir1 = { x: -Math.SQRT1_2, z: -Math.SQRT1_2 };
    let P2 = { x: P1.x + L1 * dir1.x, z: P1.z + L1 * dir1.z };
    let normRight = { x: -Math.SQRT1_2, z: Math.SQRT1_2 };
    let C2 = { x: P2.x + R * normRight.x, z: P2.z + R * normRight.z };
    let P3 = { x: C2.x + R * Math.cos(degToRad(-225)), z: C2.z + R * Math.sin(degToRad(-225)) };
    let dir3 = { x: Math.SQRT1_2, z: Math.SQRT1_2 };
    let targetX = (X0 - R) + R * Math.SQRT1_2;
    let L2 = (targetX - P3.x) / Math.SQRT1_2;
    let P4 = { x: P3.x + L2 * dir3.x, z: P3.z + L2 * dir3.z };
    let C3 = { x: X0 - R, z: P4.z - R * Math.sin(degToRad(-45)) };
    let P_rollout = { x: C3.x + R, z: C3.z };

    console.log("Start (VOR):", { x: X0, z: Z_VOR });
    console.log("Rollout point on centerline:", P_rollout);
    console.log("Rollout X error:", Math.abs(P_rollout.x - X0));
    console.log("End (VOR):", { x: X0, z: Z_VOR });
}

// Procedure 2: 80 / 260 Procedure Turn
function testProc2(R1 = 45) {
    console.log("\n--- PROCEDURE 2: 80 / 260 Turn ---");
    // Arc 1: 80 deg Left turn around C1 = (X0 - R1, Z_TURN).
    // Sweep angle from 0 to -80 deg.
    // End of Arc 1: P1 = C1 + R1*(cos(-80), sin(-80)).
    // Arc 2: 260 deg Right turn around C2.
    // Circle 2 must touch Circle 1 at P1 (external tangency), so C2 lies along vector from C1 through P1:
    // C2 = C1 + (R1 + R2) * (cos(-80), sin(-80)).
    // For Arc 2 to roll out tangent to X0 (X = X0) at angle 0 deg (or 360 deg):
    // C2.x + R2 = X0
    // => (X0 - R1) + (R1 + R2)*cos(-80) + R2 = X0
    // => -R1 + R1*cos(80) + R2*(1 + cos(80)) = 0
    // => R2 = R1 * (1 - cos(80)) / (1 + cos(80))
    let cos80 = Math.cos(degToRad(80));
    let sin80 = Math.sin(degToRad(80));
    let R2 = R1 * (1 - cos80) / (1 + cos80);
    console.log(`R1: ${R1}, R2: ${R2.toFixed(3)}`);

    let C1 = { x: X0 - R1, z: Z_TURN };
    let P1 = { x: C1.x + R1 * Math.cos(degToRad(-80)), z: C1.z + R1 * Math.sin(degToRad(-80)) };
    let C2 = { x: C1.x + (R1 + R2) * Math.cos(degToRad(-80)), z: C1.z + (R1 + R2) * Math.sin(degToRad(-80)) };
    
    // In Arc 2, at P1, vector from C2 to P1 is -(cos(-80), sin(-80)) = (cos(100), sin(100)).
    // So angle starts at 100 deg and sweeps clockwise (or counter-clockwise) 260 deg to 360 deg (0 deg)!
    // Let's verify at angle 0 deg:
    let P_rollout = { x: C2.x + R2, z: C2.z };
    console.log("Start (VOR):", { x: X0, z: Z_VOR });
    console.log("P1 (transition):", P1);
    console.log("Rollout point on centerline:", P_rollout);
    console.log("Rollout X error:", Math.abs(P_rollout.x - X0));
    console.log("End (VOR):", { x: X0, z: Z_VOR });
}

// Procedure 3: Base Turn (Teardrop)
function testProc3(R_base = 55, thetaDeg = 15) {
    console.log("\n--- PROCEDURE 3: Base Turn (Teardrop) ---");
    // Diverges from VOR at thetaDeg to the left of -Z:
    // Outbound track: heading thetaDeg to the left of -Z => dir = (-sin(theta), -cos(theta)).
    // Length L_base:
    // After straight leg of length L, executes a continuous Right turn of radius R_base.
    // Turn is 180 + theta degrees back to +Z tangent to centerline X0!
    // Tangency condition to X0:
    // Center C of right turn is to the right of dir.
    // dir = (-sin theta, -cos theta). Right normal: (cos theta, -sin theta) in standard frame?
    // Let's check: cross((0,1,0), (-sin, 0, -cos)) = (-cos, 0, sin).
    // Center C = P_end + R_base * (-cos theta, sin theta)?
    // Let's check: if theta = 0, dir = (0, -1). Right is (-1, 0).
    // So for theta=0, normal is (-1, 0). Indeed (-cos 0, sin 0) = (-1, 0).
    // Now: C.x = P_end.x - R_base * cos(theta).
    // P_end.x = X0 - L * sin(theta).
    // So C.x = X0 - L * sin(theta) - R_base * cos(theta).
    // For the turn to roll out tangent to X0 heading +Z from the left (X < X0):
    // The rollout point must be C.x + R_base = X0!
    // => X0 - L*sin(theta) - R_base*cos(theta) + R_base = X0
    // => L * sin(theta) = R_base * (1 - cos(theta))? Wait!
    // Wait! Is C to the left or to the right of X0?
    // P_end is at X < X0. The airplane turns RIGHT towards the centerline!
    // If turning right, center C is inside the turn, which is towards the RIGHT (towards X0)!
    // Let's check: if flying along dir = (-sin theta, -cos theta):
    // Looking in direction of flight, RIGHT is towards the runway centerline!
    // Normal to the RIGHT:
    // Forward = (-sin, -cos).
    // In Unity: Vector3.Cross(Vector3.up, forward) = Vector3.Cross((0,1,0), (-sin, 0, -cos)) = (-cos, 0, sin).
    // Wait! Vector3.Cross((0,1,0), (0,0,-1)):
    // Cross(Y, Z) = X. Here forward is -Z, so Cross(Y, -Z) = -X!
    // -X is West (to the LEFT in world space)!
    // BUT looking South (towards -Z), West (-X) is to YOUR RIGHT!
    // Which means turning RIGHT in aircraft frame turns towards -X (further away from centerline)?
    // WAIT! In aircraft frame:
    // You are flying SOUTH (towards -Z).
    // Your left wing is East (+X). Your right wing is West (-X).
    // If you turn RIGHT, you go towards WEST (-X)!
    // But in a Base Turn, the outbound leg is to the LEFT (West, -X),
    // and the turn is to the RIGHT (clockwise, back towards +X and +Z)!
    // So if you turn RIGHT, your center is to your RIGHT (West)??
    // WAIT! Clockwise from above (XZ plane looking down from +Y):
    // Let's verify:
    // In Unity top-down view (looking down from +Y):
    // +X is East (right on screen), +Z is North (up on screen).
    // Outbound track is going South (down on screen) and slightly West (left on screen).
    // To return to centerline (+X), you must turn to the RIGHT or LEFT?
    // If you are going South-West, turning towards East (+X) is turning LEFT (counter-clockwise) or RIGHT?
    // Heading South-West (225 deg or 195 deg):
    // Clockwise (increasing heading): 195 -> 270 (West) -> 360 (North). That turns WEST first!
    // Counter-clockwise (decreasing heading): 195 -> 180 (South) -> 090 (East).
    // Let's check ICAO Doc 8168 diagram!
    console.log("Checking Base Turn direction from ICAO diagram...");
}

testProc2();
testProc3();
