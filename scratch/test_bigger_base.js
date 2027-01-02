const X0 = 581.8;
const Z_vor = -1769.1;

for (const thetaDeg of [20, 22, 24, 25]) {
  for (const R of [55, 60, 65, 70, 75]) {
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
    const totalWidth = 2 * R;
    const minX = C.x - R;
    console.log(`theta: ${thetaDeg} deg, R: ${R} -> L: ${L.toFixed(1)}, Width: ${totalWidth.toFixed(1)}, minX: ${minX.toFixed(1)}, P_turn: (${P_turn.x.toFixed(1)}, ${P_turn.z.toFixed(1)}), Z_rollout: ${Z_rollout.toFixed(1)}`);
  }
}
