// scratch/verify_base_turn.js
const X0 = 571.8;
const Z_VOR = -1769.1;

function degToRad(deg) { return deg * Math.PI / 180; }

function testBaseTurn(R_base = 55, thetaDeg = 15) {
    let theta = degToRad(thetaDeg);
    let L = R_base * (1 + Math.cos(theta)) / Math.sin(theta);
    console.log(`Base Turn: R=${R_base}, theta=${thetaDeg} deg => L=${L.toFixed(2)}`);

    let P_turn = {
        x: X0 - L * Math.sin(theta),
        z: Z_VOR - L * Math.cos(theta)
    };

    let C = {
        x: P_turn.x + R_base * Math.cos(theta),
        z: P_turn.z - R_base * Math.sin(theta)
    };

    console.log("VOR:", { x: X0, z: Z_VOR });
    console.log("P_turn (end of outbound):", P_turn);
    console.log("Turn Center C:", C);
    console.log("C.x should equal X0 - R_base:", X0 - R_base, "actual C.x:", C.x);

    // Rollout point on circle heading North (+Z):
    let P_rollout = {
        x: C.x + R_base,
        z: C.z
    };
    console.log("P_rollout:", P_rollout);
    console.log("Centerline X error:", Math.abs(P_rollout.x - X0));
    console.log("Total turn angle:", (180 + thetaDeg), "degrees");
}

testBaseTurn(55, 15);
testBaseTurn(50, 18);
testBaseTurn(45, 20);
