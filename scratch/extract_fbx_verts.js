const fs = require('fs');
const zlib = require('zlib');

const buf = fs.readFileSync('Assets/Project Files/3D Assets/SATELLITE/Minimum Decision Altitudes.fbx');

let offset = 27;

function readNode() {
  if (offset >= buf.length - 13) return null;
  const endOffset = buf.readUInt32LE(offset);
  const numProperties = buf.readUInt32LE(offset + 4);
  const propertyListLen = buf.readUInt32LE(offset + 8);
  const nameLen = buf.readUInt8(offset + 12);
  offset += 13;

  if (endOffset === 0) return null;

  const name = buf.toString('utf8', offset, offset + nameLen);
  offset += nameLen;

  const properties = [];
  for (let i = 0; i < numProperties; i++) {
    const typeCode = String.fromCharCode(buf.readUInt8(offset++));
    if (typeCode === 'd') { properties.push(buf.readDoubleLE(offset)); offset += 8; }
    else if (typeCode === 'f') { properties.push(buf.readFloatLE(offset)); offset += 4; }
    else if (typeCode === 'i') { properties.push(buf.readInt32LE(offset)); offset += 4; }
    else if (typeCode === 'l') { properties.push(buf.readBigInt64LE(offset)); offset += 8; }
    else if (typeCode === 'b' || typeCode === 'c') { properties.push(buf.readUInt8(offset++)); }
    else if (typeCode === 'S' || typeCode === 'R') {
      const len = buf.readUInt32LE(offset); offset += 4;
      properties.push(buf.toString('utf8', offset, offset + len)); offset += len;
    }
    else if (['D','F','I','L','B','C'].includes(typeCode)) {
      const arrayLen = buf.readUInt32LE(offset);
      const encoding = buf.readUInt32LE(offset + 4);
      const compLen = buf.readUInt32LE(offset + 8);
      offset += 12;
      let rawData;
      if (encoding === 1) {
        rawData = zlib.inflateSync(buf.subarray(offset, offset + compLen));
        offset += compLen;
      } else {
        rawData = buf.subarray(offset, offset + compLen);
        offset += compLen;
      }
      properties.push({ typeCode, arrayLen, rawData });
    } else {
      console.log('Unknown typecode:', typeCode, 'at offset:', offset);
    }
  }

  const children = [];
  while (offset < endOffset) {
    const child = readNode();
    if (child) children.push(child);
    else break;
  }
  offset = endOffset;
  return { name, properties, children };
}

const rootNodes = [];
while (offset < buf.length - 13) {
  const node = readNode();
  if (node) rootNodes.push(node);
  else break;
}

function findNodes(node, name, results = []) {
  if (node.name === name) results.push(node);
  for (const c of node.children) findNodes(c, name, results);
  return results;
}

for (const root of rootNodes) {
  const geomNodes = findNodes(root, 'Geometry');
  for (const g of geomNodes) {
    const vertNodes = findNodes(g, 'Vertices');
    for (const v of vertNodes) {
      const arr = v.properties[0];
      if (arr && arr.rawData) {
        console.log('Geometry Vertices count:', arr.arrayLen);
        const floats = [];
        for (let i = 0; i < arr.rawData.length; i += 8) {
          floats.push(arr.rawData.readDoubleLE(i));
        }
        for (let i = 0; i < floats.length; i += 3) {
          console.log(`V[${i/3}]: X=${floats[i].toFixed(2)}, Y=${floats[i+1].toFixed(2)}, Z=${floats[i+2].toFixed(2)}`);
        }
      }
    }
  }
}
