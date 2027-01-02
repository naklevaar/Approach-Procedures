const fs = require("fs");
const code = fs.readFileSync("Assets/SequentialPathSetController.cs", "utf8");

let openBraces = 0, closeBraces = 0;
let openParens = 0, closeParens = 0;

for (let i = 0; i < code.length; i++) {
  const c = code[i];
  if (c === "{") openBraces++;
  else if (c === "}") closeBraces++;
  else if (c === "(") openParens++;
  else if (c === ")") closeParens++;
}

console.log("Braces: open =", openBraces, "close =", closeBraces, "balanced =", openBraces === closeBraces);
console.log("Parens: open =", openParens, "close =", closeParens, "balanced =", openParens === closeParens);
