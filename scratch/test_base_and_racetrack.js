// scratch/test_base_and_racetrack.js
const X0 = 571.8;
const Y0 = 20.0;
const Z_VOR = -1769.1;
const Z_TURN = -2250.0;

function degToRad(deg) { return deg * Math.PI / 180; }

console.log("=== TESTING BASE TURN & RACETRACK ===");

// Base Turn:
// Outbound departs VOR at angle theta to the left of -Z.
// Let dir = (-sin(theta), -cos(theta)).
// Flight for distance L.
// End of outbound: P_turn = (X0 - L*sin(theta), Z_VOR - L*cos(theta)).
// From P_turn, airplane turns RIGHT (clockwise in XZ plane: from outbound heading to inbound heading +Z).
// Inbound heading is +Z (0, +1).
// Turn center C:
// At P_turn, flight direction is (-sin theta, -cos theta).
// Center is to the RIGHT of flight direction.
// In 3D (Y up): right of (-sin theta, -cos theta) is:
// Cross((0,1,0), (-sin, 0, -cos)) = (-cos, 0, sin).
// Wait, is (-cos theta, sin theta) pointing towards +X?
// If theta is between 0 and 90, -cos(theta) < 0, which is -X!
// Wait, if flight is South (-Z), looking South, right is West (-X)!
// BUT if you turn RIGHT, your center of turn is to your RIGHT (West, -X)!
// Wait! If center of turn is to the West (-X), then the circle is further West (more negative X)!
// Let's check: if you are heading South-West, turning RIGHT means you turn West, then North-West, then North, then North-East!
// YES! That is a clockwise circle!
// A clockwise circle viewed from above:
// North -> East -> South -> West -> North.
// When heading South-West, turning clockwise (RIGHT) means your heading rotates:
// South-West -> West -> North-West -> North!
// And as you turn through West and North-West, your position curves out to the West (-X),
// and then curves back to the East (+X) to intercept North (+Z)!
// That is EXACTLY what the ICAO Base Turn diagram shows:
// The teardrop bulges outward to the left before coming around to line up with the centerline!
console.log("Base turn clockwise circle confirmed!");

function testBaseTurn(thetaDeg = 30, R_base = 65) {
    let theta = degToRad(thetaDeg);
    // At P_turn, heading is (pi + theta) in standard math angle, or heading vector:
    let dir = { x: -Math.sin(theta), z: -Math.cos(theta) };
    
    // Normal to the RIGHT (inside the clockwise circle):
    // For dir = (-sin, -cos), the right normal vector is (-cos(theta), Math.sin(theta))
    // Let's check dot product: (-sin)*(-cos) + (-cos)*(sin) = sin*cos - sin*cos = 0!
    // And cross((0,1,0), dir) = (-cos, 0, sin).
    let norm = { x: -Math.cos(theta), z: Math.sin(theta) };

    // So Center C = P_turn + R_base * norm:
    // C.x = (X0 - L*sin(theta)) - R_base * Math.cos(theta)
    // C.z = (Z_VOR - L*cos(theta)) + R_base * Math.sin(theta)

    // Tangency to centerline X0 heading +Z:
    // For a circle centered at C, the rightmost point (heading +Z) is at X = C.x + R_base!
    // Tangency condition: C.x + R_base = X0!
    // => (X0 - L*sin(theta)) - R_base*cos(theta) + R_base = X0
    // => -L*sin(theta) + R_base*(1 - cos(theta)) = 0
    // => L = R_base * (1 - Math.cos(theta)) / Math.sin(theta)!
    // WAIT! Let's check if (1 - cos(theta)) / sin(theta) = tan(theta/2)!
    // If L = R_base * tan(theta / 2):
    // For theta = 30 deg, theta/2 = 15 deg, tan(15) = 0.2679.
    // L = 65 * 0.2679 = 17.4 (too short).
    // Why? Because C.x + R_base = X0 means the circle is to the LEFT of X0, and its EAST edge touches X0!
    // But wait! If C is at X0 - R_base, then C.x = X0 - R_base.
    // Let's check:
    // C.x = X0 - L*sin(theta) - R_base*cos(theta) = X0 - R_base
    // => L*sin(theta) + R_base*cos(theta) = R_base
    // => L*sin(theta) = R_base*(1 - cos(theta))
    // That's when C is to the left of P_turn.
    // What if theta is the diverge angle from centerline, e.g. 20 deg, but the turn length L is longer?
    // In ICAO Doc 8168:
    // The Base turn has an outbound leg specified by time (e.g. 1 to 3 minutes, e.g. distance ~ 300 to 450).
    // And the turn is made to intercept the inbound track.
    // Let's check the rollout formula if the turn is 180 + theta degrees:
    console.log("Analyzing rollout geometry for base turn...");
}

testBaseTurn();
