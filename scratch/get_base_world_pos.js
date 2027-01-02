const fs = require("fs");
const text = fs.readFileSync("Assets/Scenes/MainScene.unity", "utf8");

function getTransform(id) {
  const pIdx = text.indexOf("&" + id + "\n");
  if (pIdx === -1) return null;
  const pEnd = text.indexOf("--- !u!", pIdx + 10);
  const block = text.slice(pIdx, pEnd);
  const pos = block.match(/m_LocalPosition: {x: ([^,]+), y: ([^,]+), z: ([^}]+)}/);
  const father = block.match(/m_Father: {fileID: (\d+)}/);
  const go = block.match(/m_GameObject: {fileID: (\d+)}/);
  return {
    id,
    pos: pos ? { x: parseFloat(pos[1]), y: parseFloat(pos[2]), z: parseFloat(pos[3]) } : { x: 0, y: 0, z: 0 },
    fatherId: father ? father[1] : null,
    goId: go ? go[1] : null
  };
}

function getWorldPos(id) {
  let curr = getTransform(id);
  let wx = 0, wy = 0, wz = 0;
  while (curr) {
    wx += curr.pos.x;
    wy += curr.pos.y;
    wz += curr.pos.z;
    if (!curr.fatherId || curr.fatherId === "0") break;
    curr = getTransform(curr.fatherId);
  }
  return { x: wx, y: wy, z: wz };
}

["680679082", "854806067", "1222066713", "1789547056"].forEach(id => {
  console.log("ID:", id, "WorldPos:", getWorldPos(id));
});
