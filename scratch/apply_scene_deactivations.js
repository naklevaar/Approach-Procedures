const fs = require('fs');

const scenePath = 'Assets/Scenes/MainScene.unity';
let scene = fs.readFileSync(scenePath, 'utf8');

// Target 1: MissedApproachFlightController
const target1 = `--- !u!1 &1841522683
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - component: {fileID: 1841522686}
  - component: {fileID: 1841522685}
  - component: {fileID: 1841522684}
  m_Layer: 0
  m_Name: MissedApproachFlightController
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1`;

const replacement1 = `--- !u!1 &1841522683
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - component: {fileID: 1841522686}
  - component: {fileID: 1841522685}
  - component: {fileID: 1841522684}
  m_Layer: 0
  m_Name: MissedApproachFlightController
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 0`;

// Target 2: SequentialPathSetController
const target2 = `--- !u!1 &1425996628
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - component: {fileID: 1425996630}
  - component: {fileID: 1425996629}
  - component: {fileID: 1425996631}
  m_Layer: 0
  m_Name: SequentialPathSetController
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1`;

const replacement2 = `--- !u!1 &1425996628
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - component: {fileID: 1425996630}
  - component: {fileID: 1425996629}
  - component: {fileID: 1425996631}
  m_Layer: 0
  m_Name: SequentialPathSetController
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 0`;

// Normalize CRLF to LF for matching
const isCRLF = scene.includes('\r\n');
const normalizedTarget1 = isCRLF ? target1.replace(/\n/g, '\r\n') : target1;
const normalizedReplacement1 = isCRLF ? replacement1.replace(/\n/g, '\r\n') : replacement1;

const normalizedTarget2 = isCRLF ? target2.replace(/\n/g, '\r\n') : target2;
const normalizedReplacement2 = isCRLF ? replacement2.replace(/\n/g, '\r\n') : replacement2;

if (!scene.includes(normalizedTarget1)) {
    console.error('Target 1 not found in scene!');
    process.exit(1);
}

if (!scene.includes(normalizedTarget2)) {
    console.error('Target 2 not found in scene!');
    process.exit(1);
}

scene = scene.replace(normalizedTarget1, normalizedReplacement1);
scene = scene.replace(normalizedTarget2, normalizedReplacement2);

fs.writeFileSync(scenePath, scene, 'utf8');
console.log('Successfully updated MainScene.unity: MissedApproachFlightController and SequentialPathSetController set to m_IsActive: 0');
