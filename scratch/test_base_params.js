const X0 = 581.8;
const Z_vor = -1769.1;

for (const thetaDeg of [20, 25, 30, 35, 40]) {
  for (const R of [35, 38, 40, 45, 50]) {
    const theta = thetaDeg * Math.PI / 180;
    const L = R * (1 + Math.cos(theta)) / Math.sin(theta);
    const P_turn = {
      x: X0 - L * Math.sin(theta),
      z: Z_vor - L * Math.cos(theta)
    };
    const C = {
      x: P_turn.x + R * Math.cos(theta),
      z: P_turn.z - R * Math.sin(theta)
    };
    const Z_rollout = C.z;
    if (Z_rollout >= -2400 && Z_rollout <= -1980 && P_turn.x >= 300) {
      console.log(`theta: ${thetaDeg} deg, R: ${R} -> L: ${L.toFixed(1)}, P_turn: (${P_turn.x.toFixed(1)}, ${P_turn.z.toFixed(1)}), Z_rollout: ${Z_rollout.toFixed(1)}, MaxLeftX: ${(C.x - R).toFixed(1)}`);
    }
  }
}
