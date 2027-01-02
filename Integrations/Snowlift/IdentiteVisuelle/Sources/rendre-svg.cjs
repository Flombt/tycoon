const fs = require("node:fs");
const { Resvg } = require(process.argv[2]);
const [input, output, size] = process.argv.slice(3);
const svg = fs.readFileSync(input, "utf8");
const renderer = new Resvg(svg, { fitTo: { mode: "width", value: Number(size) } });
fs.writeFileSync(output, renderer.render().asPng());
