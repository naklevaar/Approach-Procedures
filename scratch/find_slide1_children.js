const fs = require('fs');
const readline = require('readline');

async function main() {
  const fileStream = fs.createReadStream('Assets/Scenes/MainScene.unity');
  const rl = readline.createInterface({ input: fileStream, crlfDelay: Infinity });

  let currentBlock = [];
  let transforms = new Map(); // id -> { fatherId, childrenIds, goId }
  let gameObjects = new Map(); // id -> name

  let currentId = null;
  let currentType = null;

  for await (const line of rl) {
    if (line.startsWith('--- !u!')) {
      if (currentId && currentBlock.length > 0) {
        parseBlock(currentId, currentType, currentBlock, transforms, gameObjects);
      }
      const parts = line.split(' ');
      currentType = parts[1].replace('!u!', '');
      currentId = parts[2].replace('&', '');
      currentBlock = [line];
    } else {
      if (currentBlock.length < 60) {
        currentBlock.push(line);
      }
    }
  }
  if (currentId && currentBlock.length > 0) {
    parseBlock(currentId, currentType, currentBlock, transforms, gameObjects);
  }

  // Find 1st Page UI GameObject ID
  let targetGoId = null;
  for (const [id, name] of gameObjects.entries()) {
    if (name === '1st Page UI') {
      targetGoId = id;
      break;
    }
  }

  console.log('Target GO ID:', targetGoId);

  // Find Transform matching targetGoId
  let targetTrId = null;
  for (const [id, tr] of transforms.entries()) {
    if (tr.goId === targetGoId) {
      targetTrId = id;
      break;
    }
  }

  console.log('Target Tr ID:', targetTrId);

  const visited = new Set();
  function printTree(trId, depth) {
    if (visited.has(trId)) return;
    visited.add(trId);

    const tr = transforms.get(trId);
    if (!tr) return;
    const name = gameObjects.get(tr.goId) || '(unknown)';
    console.log('  '.repeat(depth) + '- ' + name + ' (GO: ' + tr.goId + ', Tr: ' + trId + ')');

    for (const childId of tr.childrenIds) {
      printTree(childId, depth + 1);
    }
  }

  printTree(targetTrId, 0);
}

function parseBlock(id, type, lines, transforms, gameObjects) {
  if (type === '1') { // GameObject
    let name = '';
    for (const l of lines) {
      if (l.startsWith('  m_Name: ')) {
        name = l.substring('  m_Name: '.length).trim();
        break;
      }
    }
    gameObjects.set(id, name);
  } else if (type === '4' || type === '224') { // Transform / RectTransform
    let fatherId = null;
    let goId = null;
    let childrenIds = [];

    for (let i = 0; i < lines.length; i++) {
      const l = lines[i];
      if (l.startsWith('  m_Father: {fileID: ')) {
        fatherId = l.substring('  m_Father: {fileID: '.length).split('}')[0];
      }
      if (l.startsWith('  m_GameObject: {fileID: ')) {
        goId = l.substring('  m_GameObject: {fileID: '.length).split('}')[0];
      }
      if (l.includes('m_Children:')) {
        for (let j = i + 1; j < lines.length; j++) {
          if (lines[j].includes('fileID: ')) {
            const childId = lines[j].split('fileID: ')[1].split('}')[0];
            childrenIds.push(childId);
          } else if (!lines[j].startsWith('  - ')) {
            break;
          }
        }
      }
    }
    transforms.set(id, { fatherId, goId, childrenIds });
  }
}

main();
