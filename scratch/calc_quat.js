// Calculate quaternion in Unity conventions (roll Z, pitch X, yaw Y or Y * X)
// Unity Quaternion.Euler(x, y, z):
// q = qY * qX * qZ

function toRad(deg) { return deg * Math.PI / 180; }

function eulerToQuat(xDeg, yDeg, zDeg) {
    const x = toRad(xDeg) * 0.5;
    const y = toRad(yDeg) * 0.5;
    const z = toRad(zDeg) * 0.5;

    const cx = Math.cos(x), sx = Math.sin(x);
    const cy = Math.cos(y), sy = Math.sin(y);
    const cz = Math.cos(z), sz = Math.sin(z);

    // Unity order: YXZ
    const qw = cy * cx * cz + sy * sx * sz;
    const qx = cy * sx * cz + sy * cx * sz;
    const qy = sy * cx * cz - cy * sx * sz;
    const qz = cy * cx * sz - sy * sx * cz;

    return { x: qx, y: qy, z: qz, w: qw };
}

console.log('Euler (-90, 0, 0):', eulerToQuat(-90, 0, 0));
console.log('Euler (-90, 8.56, 0):', eulerToQuat(-90, 8.56, 0));
