// Camera parameters from Scene_10.asset
const camPos = { x: 610.2, y: 399.6, z: -2480.6 };
const pitchDeg = 47.7;
const pitchRad = pitchDeg * Math.PI / 180;
const fovDeg = 60.0;
const aspect = 16.0 / 9.0;

function worldToCam(p) {
    // Translate relative to camera
    const dx = p.x - camPos.x;
    const dy = p.y - camPos.y;
    const dz = p.z - camPos.z;
    
    // Rotate by pitch around X axis (Y=0, Z=0)
    // In Unity, pitch X rotates down: forward is (0, -sin(pitch), cos(pitch))
    // Cam space: X_cam = dx, Y_cam = dy*cos - dz*sin, Z_cam = dy*sin + dz*cos
    const c = Math.cos(pitchRad);
    const s = Math.sin(pitchRad);
    
    const x_cam = dx;
    const y_cam = dy * c - dz * s;
    const z_cam = dy * s + dz * c;
    
    // Perspective projection
    const tanHalfFov = Math.tan((fovDeg * Math.PI / 180) / 2);
    const y_ndc = y_cam / (z_cam * tanHalfFov);
    const x_ndc = x_cam / (z_cam * tanHalfFov * aspect);
    
    // Viewport coordinates [0, 1]
    const u = 0.5 + 0.5 * x_ndc;
    const v = 0.5 + 0.5 * y_ndc;
    
    return { z_cam, x_ndc, y_ndc, u, v, isVisible: (u >= 0 && u <= 1 && v >= 0 && v <= 1 && z_cam > 0) };
}

console.log("P0 (Start, right offset +380, Z+600):", worldToCam({ x: 581.8 + 380, y: 100, z: -1769.1 + 600 }));
console.log("P0 with +450 right, +650 Z:", worldToCam({ x: 581.8 + 450, y: 100, z: -1769.1 + 650 }));
console.log("P3 (VOR End point):", worldToCam({ x: 581.8, y: 100, z: -1769.1 }));
