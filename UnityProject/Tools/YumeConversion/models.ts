import * as T from "three";
import { RoundedBoxGeometry } from "three/examples/jsm/geometries/RoundedBoxGeometry.js";
const pi = Math.PI,
  red = 0xe74332,
  roof = 0xb52b24,
  white = 0xfff3d9,
  dark = 0x24374a,
  metal = 0x546878,
  gold = 0xffad26,
  wood = 0x965033,
  oak = 0xd68b4c,
  teal = 0x12ad9c;
const mats = new Map<number, T.MeshStandardMaterial>();
function group(p: T.Group, x = 0, y = 0, z = 0, s = 1) {
  const g = new T.Group();
  g.position.set(x, y, z);
  g.scale.setScalar(s);
  p.add(g);
  return g;
}
function mesh(
  p: T.Group,
  geo: T.BufferGeometry,
  c: number,
  x: number,
  y: number,
  z: number,
) {
  if (!mats.has(c))
    mats.set(
      c,
      new T.MeshStandardMaterial({
        color: c,
        flatShading: true,
        roughness: 0.83,
        emissive: c === 0xffdf69 ? 0xff9e22 : 0,
        emissiveIntensity: 0.65,
      }),
    );
  const m = new T.Mesh(geo, mats.get(c));
  p.add(m);
  m.position.set(x, y, z);
  return m;
}
function box(
  p: T.Group,
  c: number,
  x: number,
  y: number,
  z: number,
  w: number,
  h: number,
  d: number,
  r = 0,
) {
  return mesh(
    p,
    r ? new RoundedBoxGeometry(w, h, d, 1, r) : new T.BoxGeometry(w, h, d),
    c,
    x,
    y,
    z,
  );
}
function cyl(
  p: T.Group,
  c: number,
  x: number,
  y: number,
  z: number,
  b: number,
  t: number,
  h: number,
  n = 16,
) {
  return mesh(p, new T.CylinderGeometry(t, b, h, n), c, x, y, z);
}
function rock(
  p: T.Group,
  x: number,
  y: number,
  z: number,
  s: number,
  c = 0x7a8490,
) {
  const m = mesh(p, new T.DodecahedronGeometry(s), c, x, y, z);
  m.rotation.set(x, y, z);
  m.scale.y = 0.82;
}
function pine(p: T.Group, x: number, y: number, z: number, s: number) {
  const g = group(p, x, y, z, s);
  cyl(g, wood, 0, 0.54, 0, 0.15, 0.09, 1.08, 7);
  [0x115949, 0x147252, 0x239459, 0x49b65f].forEach((c, i) => {
    const a = cyl(
      g,
      c,
      0,
      1.05 + i * 0.43,
      0,
      0.77 - i * 0.115,
      0.045,
      1.12 - i * 0.05,
      8,
    );
    a.rotation.y = i * 0.45;
  });
}
function house(g: T.Group) {
  box(g, white, 0, 0.64, 0, 2, 1.28, 1.65);
  box(g, 0x76665d, 0, 0.1, 0, 2.07, 0.21, 1.7);
  const shape = new T.Shape();
  shape.moveTo(-1, 0);
  shape.lineTo(1, 0);
  shape.lineTo(0, 0.86);
  shape.closePath();
  mesh(
    g,
    new T.ExtrudeGeometry(shape, { depth: 1.65, bevelEnabled: false }),
    white,
    0,
    1.28,
    -0.825,
  );
  for (const i of [-1, 1]) {
    box(g, roof, 0.56 * i, 1.66, 0, 1.55, 0.14, 2.05).rotation.z = -i * 0.71;
    for (let k = 0; k < 4; k++)
      box(
        g,
        k % 2 ? red : 0xf15132,
        (0.15 + 0.29 * k) * i,
        2.16 - 0.25 * k,
        0,
        0.43,
        0.1,
        2.1,
      ).rotation.z = -i * 0.71;
    box(g, wood, i * 0.94, 0.74, 0.84, 0.105, 1.16, 0.08);
    box(g, wood, i * 1.01, 0.76, 0, 0.08, 0.71, 0.74);
    box(g, 0x36657a, i * 1.06, 0.76, 0, 0.04, 0.55, 0.58);
    box(g, white, i * 1.09, 0.76, 0, 0.03, 0.56, 0.045);
  }
  box(g, roof, 0.6, 2, -0.48, 0.35, 1, 0.37);
  box(g, 0x793b31, 0.6, 2.5, -0.48, 0.44, 0.14, 0.46);
  box(g, wood, -0.34, 0.61, 0.85, 0.66, 1.14, 0.1);
  box(g, teal, -0.34, 0.58, 0.91, 0.5, 1.02, 0.06);
  rock(g, -0.18, 0.56, 0.96, 0.05, gold);
  box(g, wood, 0.48, 0.78, 0.85, 0.61, 0.63, 0.11);
  box(g, 0xffdf69, 0.48, 0.78, 0.91, 0.48, 0.49, 0.04);
  box(g, white, 0.48, 0.78, 0.94, 0.045, 0.51, 0.03);
  box(g, white, 0.48, 0.78, 0.94, 0.5, 0.045, 0.03);
  box(g, wood, 0.48, 0.44, 0.93, 0.74, 0.09, 0.2);
  cyl(g, wood, 0, 1.57, 0.85, 0.19, 0.19, 0.08).rotation.x = pi / 2;
  cyl(g, dark, 0, 1.57, 0.91, 0.14, 0.14, 0.06).rotation.x = pi / 2;
  for (let i = 0; i < 3; i++)
    box(g, oak, -0.34, 0.04 + i * 0.05, 1.24 - i * 0.15, 0.8, 0.08, 0.18);
}
function island(g: T.Group) {
  let seed = 58;
  const rnd = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
  const n = 22,
    rs = Array.from({ length: n }, () => 2.48 + rnd() * 0.36);
  function layer(y: number, h: number, b: number, t: number, colors: number[]) {
    const geo = new T.CylinderGeometry(t, b, h, n, 1, false);
    const pos = geo.attributes.position;
    for (let i = 0; i < pos.count; i++) {
      const a = Math.round(
        (Math.atan2(pos.getX(i), pos.getZ(i)) * n) / (2 * pi),
      );
      const s = rs[(a + n) % n];
      pos.setXYZ(i, pos.getX(i) * s, pos.getY(i), pos.getZ(i) * s * 0.88);
    }
    mesh(g, geo, colors[0], 0, y, 0);
  }
  layer(-0.15, 0.32, 0.965, 1, [0x87c83c]);
  layer(-0.42, 0.28, 0.92, 0.966, [0x985233]);
  layer(-0.87, 0.72, 0.69, 0.93, [0x535765]);
  layer(-1.32, 0.42, 0.29, 0.7, [0x394456]);
  for (let i = 0; i < n; i++) {
    const a = (2 * pi * i) / n,
      r = rs[i] * 0.78;
    const m = cyl(
      g,
      [0x636476, 0x797781, 0x555969, 0x8d8381][i % 4],
      Math.sin(a) * r,
      -0.86,
      Math.cos(a) * r * 0.88,
      0.38,
      0.62,
      0.97 + rnd() * 0.64,
      6,
    );
    m.rotation.z = Math.sin(a) * -0.29;
    m.rotation.x = Math.cos(a) * 0.29;
    rock(
      g,
      Math.sin(a) * r * 0.65,
      -1.11,
      Math.cos(a) * r * 0.6,
      0.5 + rnd() * 0.43,
      0x484d5e,
    );
  }
  const l = group(g, 0.39, 0, -0.45, 1.08);
  l.name = "Beacon";
  cyl(l, 0x656578, 0, 0.13, 0, 0.94, 0.9, 0.26);
  cyl(l, dark, 0, 0.29, 0, 0.87, 0.86, 0.1);
  for (let i = 0; i < 4; i++)
    cyl(
      l,
      i % 2 ? red : white,
      0,
      0.69 + 0.7 * i,
      0,
      0.81 - i * 0.075,
      0.735 - i * 0.075,
      0.705,
    );
  cyl(l, roof, 0, 3.11, 0, 0.55, 0.73, 0.21);
  cyl(l, dark, 0, 3.25, 0, 0.87, 0.87, 0.12);
  cyl(l, white, 0, 3.34, 0, 0.56, 0.56, 0.1);
  cyl(l, red, 0, 3.44, 0, 0.51, 0.51, 0.15);
  cyl(l, 0xffdf69, 0, 3.83, 0, 0.46, 0.46, 0.66, 10);
  for (let i = 0; i < 14; i++) {
    const a = (i * pi) / 7;
    cyl(
      l,
      dark,
      0.81 * Math.sin(a),
      3.49,
      0.81 * Math.cos(a),
      0.024,
      0.024,
      0.39,
      6,
    );
    if (i % 2 === 0)
      cyl(
        l,
        dark,
        0.47 * Math.sin(a + 0.2),
        3.82,
        0.47 * Math.cos(a + 0.2),
        0.04,
        0.04,
        0.68,
        6,
      );
  }
  for (const y of [3.52, 3.69])
    mesh(l, new T.TorusGeometry(0.81, 0.026, 5, 28), dark, 0, y, 0).rotation.x =
      pi / 2;
  cyl(l, dark, 0, 4.17, 0, 0.59, 0.59, 0.11);
  cyl(l, roof, 0, 4.24, 0, 0.7, 0.7, 0.08);
  cyl(l, red, 0, 4.46, 0, 0.7, 0.11, 0.4);
  cyl(l, dark, 0, 4.8, 0, 0.045, 0.025, 0.39, 8);
  rock(l, 0, 4.69, 0, 0.105, gold);
  for (let i = 0; i < 3; i++) {
    const w = group(l);
    w.rotation.y = i * 1.43 + 0.17;
    for (let j = 0; j < 2; j++) {
      const z = 0.755 - j * 0.15;
      box(w, 0xdbbfa0, 0, 0.76 + j * 1.4, z, 0.28, 0.43, 0.08);
      box(w, dark, 0, 0.76 + j * 1.4, z + 0.04, 0.2, 0.35, 0.05);
      box(w, metal, 0, 0.53 + j * 1.4, z + 0.05, 0.33, 0.06, 0.14);
    }
  }
  house(group(g, -0.75, 0.02, 0.43, 0.76));
  pine(g, -1.79, 0, -0.32, 0.83);
  pine(g, -1.43, 0, -1.23, 0.61);
  pine(g, 1.56, 0, -0.86, 0.77);
  pine(g, 2.04, 0, -0.25, 0.52);
  pine(g, -1.89, 0, 0.64, 0.42);
  for (let i = 0; i < 7; i++) {
    box(
      g,
      0xeaba77,
      -0.98 + i * 0.14,
      0.022,
      1.25 + i * 0.16,
      0.65,
      0.05,
      0.24,
    ).rotation.y = 0.52;
  }
  for (let i = 0; i < 6; i++) {
    const a = i * 0.25 + 0.26;
    const f = group(g, 2.38 * Math.sin(a), 0, 2.04 * Math.cos(a));
    f.rotation.y = a;
    box(f, wood, 0, 0.23, 0, 0.105, 0.5, 0.11);
    if (i < 5)
      for (const y of [0.16, 0.36])
        box(f, oak, 0.28, y, -0.03, 0.59, 0.073, 0.072).rotation.y = 0.12;
  }
  for (let i = 0; i < 65; i++) {
    const x = rnd() * 4.8 - 2.4,
      z = rnd() * 4 - 2;
    if (x * x + z * z * 1.3 > 5.9 || (x < -0.02 && x > -1.5 && z > 0)) continue;
    const s = 0.085 + rnd() * 0.2;
    rock(g, x, 0.075, z, s, [0x65a928, 0x328b43, 0x8ed526, 0x797888][i % 4]);
    if (i % 3 === 0) rock(g, x, s * 0.86, z, 0.07, i % 2 ? white : gold);
  }
}
function machine(g: T.Group, station: boolean) {
  box(g, dark, 0, 0.2, 0, 3, 0.35, 1.95, 0.09);
  box(g, gold, 0, 0.41, 0, 2.92, 0.18, 1.91, 0.05);
  for (const i of [-1, 1]) {
    for (const j of [-1, 1])
      box(g, metal, 1.26 * i, 0.16, 0.79 * j, 0.46, 0.32, 0.47, 0.05);
    box(g, station ? teal : gold, 1.16 * i, 1.02, 0, 0.37, 1.26, 1.54, 0.1);
  }
  if (station) {
    box(g, teal, 0, 1.55, 0, 2.72, 2.2, 1.56, 0.13);
    box(g, white, 0, 2.73, 0, 3, 0.29, 1.93, 0.09);
    box(g, dark, 0, 1.99, 0.8, 2.13, 0.95, 0.12, 0.08);
    box(g, 0x124656, -0.26, 2, 0.87, 1.38, 0.69, 0.04);
    for (let k = 0; k < 3; k++)
      box(
        g,
        0x66ffc3,
        -0.63 + 0.15 * k,
        2.15 - k * 0.16,
        0.91,
        0.48 + 0.3 * k,
        0.065,
        0.03,
      );
    for (let k = 0; k < 2; k++)
      cyl(
        g,
        k ? red : gold,
        0.73,
        2.17 - k * 0.34,
        0.91,
        0.12,
        0.12,
        0.12,
      ).rotation.x = pi / 2;
    box(g, dark, 0, 1, 0.81, 1.89, 0.58, 0.12);
    box(g, gold, 0, 0.71, 1, 2, 0.1, 0.59);
    cyl(g, dark, 1, 2.92, 0, 0.21, 0.21, 0.12);
    cyl(g, red, 1, 3.07, 0, 0.15, 0.12, 0.23);
    return;
  }
  const drum = group(g, 0, 1.35, 0);
  drum.name = "Drum_X";
  const axle = (x: number, r: number, h: number, c: number) => {
    cyl(drum, c, x, 0, 0, r, r, h, 24).rotation.z = pi / 2;
  };
  axle(0, 0.66, 1.85, teal);
  for (let i = -5; i <= 5; i++) axle(i * 0.16, 0.68, 0.11, 0x50cebb);
  for (const i of [-1, 1]) {
    axle(i * 0.93, 0.92, 0.14, dark);
    axle(i * 1.02, 0.83, 0.08, gold);
    axle(i * 1.34, 0.44, 0.16, dark);
    axle(i * 1.44, 0.31, 0.16, metal);
    axle(i * 1.55, 0.18, 0.09, white);
  }
  box(g, teal, 0, 0.69, 0.95, 1.68, 0.07, 0.83);
  box(g, metal, 0, 0.64, 1.38, 1.81, 0.13, 0.12);
}
function book(g: T.Group) {
  box(g, white, 0, 0.29, 0, 2.2, 0.39, 2.85, 0.055);
  for (const y of [0.06, 0.53]) box(g, wood, 0, y, 0, 2.36, 0.14, 3, 0.06);
  box(g, roof, -1.1, 0.3, 0, 0.29, 0.59, 3, 0.08);
  for (const i of [-1, 1]) {
    box(g, gold, -1.1, 0.3, i * 0.97, 0.32, 0.62, 0.18, 0.04);
    box(g, gold, 1, 0.56, 1.31 * i, 0.39, 0.12, 0.4, 0.03);
  }
  cyl(g, gold, 0.1, 0.62, 0, 0.65, 0.65, 0.06, 8);
  cyl(g, dark, 0.1, 0.66, 0, 0.54, 0.54, 0.04);
  for (let i = 0; i < 4; i++) {
    const a = group(g, 0.1, 0.69, 0);
    a.rotation.y = (pi / 2) * i;
    mesh(
      a,
      new T.ConeGeometry(0.14, 0.49, 4),
      i === 0 ? red : white,
      0,
      0,
      0.21,
    ).rotation.x = pi / 2;
  }
  box(g, teal, 0.52, 0.27, 1.55, 0.27, 0.04, 0.7);
}
export const models = Array.from({ length: 6 }, (_, i) => {
  const g = new T.Group();
  if (i === 0) island(g);
  if (i === 1) house(g);
  if (i === 2) pine(g, 0, 0, 0, 1);
  if (i === 3 || i === 4) machine(g, i === 4);
  if (i === 5) book(g);
  return g;
});
