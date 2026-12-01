import * as THREE from 'three';
import {
  createPbrEnvironmentUniforms,
  createTrimSheetMaterial,
  derivePbrSetFromCanvas,
  estimatePbrMemoryMB,
  type PbrEnvironmentUniforms,
  type PbrTextureSet,
} from './rendering/PbrMaterialSystem';

export interface LevelTextures {
  asphalt: THREE.CanvasTexture;
  asphaltEW: THREE.CanvasTexture;
  asphaltIntersection: THREE.CanvasTexture;
  sidewalk: THREE.CanvasTexture;
  concreteFloor: THREE.CanvasTexture;
  concreteWall: THREE.CanvasTexture;
  bunkerDark: THREE.CanvasTexture;
  buildingBrick: THREE.CanvasTexture;
  buildingPlaster: THREE.CanvasTexture;
  buildingOffice: THREE.CanvasTexture;
  containerOlive: THREE.CanvasTexture;
  containerRust: THREE.CanvasTexture;
  containerNavy: THREE.CanvasTexture;
  containerTan: THREE.CanvasTexture;
  catwalkSteel: THREE.CanvasTexture;
  rampSteel: THREE.CanvasTexture;
  sandbag: THREE.CanvasTexture;
  crateWood: THREE.CanvasTexture;
  barricadeWood: THREE.CanvasTexture;
  dumpsterSteel: THREE.CanvasTexture;
  industrialTank: THREE.CanvasTexture;
  warehouseSiding: THREE.CanvasTexture;
  canyonRock: THREE.CanvasTexture;
  dirtGround: THREE.CanvasTexture;
  helipad: THREE.CanvasTexture;
  contactShadow: THREE.CanvasTexture;
  skyTexture: THREE.CanvasTexture;
  snowGround: THREE.CanvasTexture;
  snowRoad: THREE.CanvasTexture;
  snowRoadEW: THREE.CanvasTexture;
  frozenIce: THREE.CanvasTexture;
  arcticBunker: THREE.CanvasTexture;
  arcticHangar: THREE.CanvasTexture;
  // Enhanced surface variation & Level 3 desert citadel textures
  plazaStone: THREE.CanvasTexture;
  cautionStripe: THREE.CanvasTexture;
  desertSand: THREE.CanvasTexture;
  sandstoneWall: THREE.CanvasTexture;
  canyonCliff: THREE.CanvasTexture;
  desertRoad: THREE.CanvasTexture;
  desertRoadEW: THREE.CanvasTexture;
  damConcrete: THREE.CanvasTexture;
  solarPanel: THREE.CanvasTexture;
  citadelTile: THREE.CanvasTexture;
  ochrePlaster: THREE.CanvasTexture;
  pbrSets: Record<string, PbrTextureSet>;
  pbrUniforms: PbrEnvironmentUniforms;
  trimSheetMaterial: THREE.MeshStandardMaterial;
  gpuMemoryMB: number;
}

function makeCanvas(width: number, height: number): [HTMLCanvasElement, CanvasRenderingContext2D] {
  const canvas = document.createElement('canvas');
  canvas.width = width;
  canvas.height = height;
  const ctx = canvas.getContext('2d')!;
  return [canvas, ctx];
}

function finalizeTexture(
  canvas: HTMLCanvasElement,
  anisotropy: number,
  repeatX = 1,
  repeatY = 1,
): THREE.CanvasTexture {
  const tex = new THREE.CanvasTexture(canvas);
  tex.colorSpace = THREE.SRGBColorSpace;
  tex.wrapS = THREE.RepeatWrapping;
  tex.wrapT = THREE.RepeatWrapping;
  tex.repeat.set(repeatX, repeatY);
  tex.anisotropy = anisotropy;
  tex.needsUpdate = true;
  return tex;
}

function addGrain(ctx: CanvasRenderingContext2D, w: number, h: number, count: number, maxAlpha: number): void {
  for (let i = 0; i < count; i++) {
    const x = Math.random() * w;
    const y = Math.random() * h;
    const a = Math.random() * maxAlpha;
    ctx.fillStyle = Math.random() > 0.5 ? `rgba(255,255,255,${a})` : `rgba(0,0,0,${a})`;
    ctx.fillRect(x, y, 2 + Math.random() * 2, 2 + Math.random() * 2);
  }
}

function createAsphaltTexture(anisotropy: number, horizontal = false): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#292d34';
  ctx.fillRect(0, 0, 512, 512);
  addGrain(ctx, 512, 512, 4200, 0.085);

  if (horizontal) {
    ctx.save();
    ctx.translate(256, 256);
    ctx.rotate(Math.PI / 2);
    ctx.translate(-256, -256);
  }

  // Subtle tire wear tracks
  ctx.fillStyle = 'rgba(14, 16, 20, 0.28)';
  ctx.fillRect(88, 0, 82, 512);
  ctx.fillRect(342, 0, 82, 512);

  // Double dashed urban road divider
  ctx.fillStyle = 'rgba(217, 165, 48, 0.78)';
  ctx.fillRect(248, 22, 16, 172);
  ctx.fillRect(248, 286, 16, 172);

  // Curbside lane edge lines
  ctx.fillStyle = 'rgba(220, 226, 236, 0.42)';
  ctx.fillRect(20, 0, 10, 512);
  ctx.fillRect(482, 0, 10, 512);

  // Weathered tar cracks
  ctx.strokeStyle = 'rgba(10, 12, 16, 0.52)';
  ctx.lineWidth = 2;
  ctx.beginPath();
  ctx.moveTo(110, 100);
  ctx.lineTo(156, 158);
  ctx.lineTo(138, 224);
  ctx.moveTo(394, 290);
  ctx.lineTo(348, 360);
  ctx.moveTo(220, 410);
  ctx.lineTo(270, 452);
  ctx.stroke();

  if (horizontal) {
    ctx.restore();
  }

  return finalizeTexture(canvas, anisotropy);
}

function createAsphaltIntersectionTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#292d34';
  ctx.fillRect(0, 0, 512, 512);
  addGrain(ctx, 512, 512, 4000, 0.085);

  // Zebra crosswalk stripes on all 4 edges
  ctx.fillStyle = 'rgba(228, 232, 238, 0.65)';
  for (let i = 68; i < 444; i += 44) {
    // North & South crosswalks
    ctx.fillRect(i, 18, 24, 54);
    ctx.fillRect(i, 440, 24, 54);
    // West & East crosswalks
    ctx.fillRect(18, i, 54, 24);
    ctx.fillRect(440, i, 54, 24);
  }

  // Stop lines
  ctx.fillStyle = 'rgba(235, 240, 246, 0.45)';
  ctx.fillRect(80, 82, 352, 8);
  ctx.fillRect(80, 422, 352, 8);
  ctx.fillRect(82, 80, 8, 352);
  ctx.fillRect(422, 80, 8, 352);

  return finalizeTexture(canvas, anisotropy);
}

function createSidewalkTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#8b8e92';
  ctx.fillRect(0, 0, 512, 512);
  addGrain(ctx, 512, 512, 3200, 0.08);

  // Paving stone grid
  ctx.strokeStyle = 'rgba(42, 46, 52, 0.58)';
  ctx.lineWidth = 3;
  for (let i = 0; i <= 512; i += 128) {
    ctx.beginPath();
    ctx.moveTo(i, 0);
    ctx.lineTo(i, 512);
    ctx.moveTo(0, i);
    ctx.lineTo(512, i);
    ctx.stroke();
  }

  // Subtle weathered stains on paving slabs
  for (let i = 0; i < 10; i++) {
    const gx = Math.random() * 512;
    const gy = Math.random() * 512;
    const r = 28 + Math.random() * 52;
    const g = ctx.createRadialGradient(gx, gy, 3, gx, gy, r);
    g.addColorStop(0, 'rgba(35, 36, 38, 0.2)');
    g.addColorStop(1, 'rgba(35, 36, 38, 0)');
    ctx.fillStyle = g;
    ctx.fillRect(gx - r, gy - r, r * 2, r * 2);
  }

  return finalizeTexture(canvas, anisotropy);
}

function createBuildingFacadeTexture(
  opts: {
    wallHex: string;
    trimHex: string;
    groundHex: string;
    brickLines?: boolean;
    windowCols: number;
    windowRows: number;
    warmLitChance: number;
  },
  anisotropy: number,
): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = opts.wallHex;
  ctx.fillRect(0, 0, 512, 512);

  if (opts.brickLines) {
    // Staggered running-bond masonry courses with subtle tone variation
    for (let row = 0; row < 32; row++) {
      const y = row * 16;
      const offset = (row % 2) * 20;
      for (let bx = -20 + offset; bx < 512; bx += 40) {
        const shade = (Math.random() - 0.5) * 22;
        ctx.fillStyle = shade > 0 ? `rgba(255,235,215,${shade / 240})` : `rgba(18,10,8,${-shade / 220})`;
        ctx.fillRect(bx + 1, y + 1, 38, 14);
      }
    }
    ctx.strokeStyle = 'rgba(26, 16, 12, 0.26)';
    ctx.lineWidth = 1.5;
    for (let y = 0; y < 512; y += 16) {
      ctx.beginPath();
      ctx.moveTo(0, y);
      ctx.lineTo(512, y);
      ctx.stroke();
    }
  }

  addGrain(ctx, 512, 512, 3600, 0.085);

  // Ground-floor concrete plinth / storefront wainscot + recessed transom band
  ctx.fillStyle = opts.groundHex;
  ctx.fillRect(0, 412, 512, 100);
  ctx.fillStyle = 'rgba(0, 0, 0, 0.22)';
  ctx.fillRect(0, 414, 512, 5);
  ctx.fillStyle = opts.trimHex;
  ctx.fillRect(0, 398, 512, 16);
  ctx.fillRect(0, 0, 512, 20);
  ctx.fillStyle = 'rgba(0, 0, 0, 0.24)';
  ctx.fillRect(0, 20, 512, 5);

  // Story floor ledges & detailed recessed windows
  const topArea = 382;
  const rowH = topArea / opts.windowRows;
  const colW = 512 / opts.windowCols;

  for (let r = 0; r < opts.windowRows; r++) {
    const ry = 24 + r * rowH;
    // Horizontal cornice ledge + underside drop shadow
    ctx.fillStyle = opts.trimHex;
    ctx.fillRect(0, ry + rowH - 8, 512, 6);
    ctx.fillStyle = 'rgba(0, 0, 0, 0.22)';
    ctx.fillRect(0, ry + rowH - 2, 512, 4);

    for (let c = 0; c < opts.windowCols; c++) {
      const wx = c * colW + colW * 0.19;
      const ww = colW * 0.62;
      const wy = ry + rowH * 0.15;
      const wh = rowH * 0.6;

      // Stone window lintel header cap with shadow underneath
      ctx.fillStyle = opts.trimHex;
      ctx.fillRect(wx - 7, wy - 10, ww + 14, 7);
      ctx.fillStyle = 'rgba(0, 0, 0, 0.34)';
      ctx.fillRect(wx - 5, wy - 3, ww + 10, 4);

      // Recessed deep window frame
      ctx.fillStyle = '#181e26';
      ctx.fillRect(wx - 4, wy - 2, ww + 8, wh + 6);

      // Glass pane (dark dusty reflection or occasional warm interior glow)
      const lit = Math.random() < opts.warmLitChance;
      const glassGrad = ctx.createLinearGradient(wx, wy, wx, wy + wh);
      if (lit) {
        glassGrad.addColorStop(0, '#d4a359');
        glassGrad.addColorStop(0.6, '#9c6f33');
        glassGrad.addColorStop(1, '#684722');
      } else {
        glassGrad.addColorStop(0, '#33485e');
        glassGrad.addColorStop(0.5, '#1e2a38');
        glassGrad.addColorStop(1, '#111820');
      }
      ctx.fillStyle = glassGrad;
      ctx.fillRect(wx, wy, ww, wh);

      // Subtle diagonal glass specular reflection streak
      ctx.fillStyle = 'rgba(215, 232, 250, 0.12)';
      ctx.beginPath();
      ctx.moveTo(wx + 2, wy + 2);
      ctx.lineTo(wx + ww * 0.45, wy + 2);
      ctx.lineTo(wx + 2, wy + wh * 0.55);
      ctx.closePath();
      ctx.fill();

      // Occasional half-drawn interior venetian blinds for lived-in variety
      if (Math.random() < 0.38) {
        const blindH = wh * (0.28 + Math.random() * 0.28);
        ctx.fillStyle = lit ? 'rgba(65, 42, 18, 0.42)' : 'rgba(180, 188, 196, 0.22)';
        ctx.fillRect(wx, wy, ww, blindH);
      }

      // Mullion crossbars
      ctx.fillStyle = '#28303a';
      ctx.fillRect(wx + ww * 0.48, wy, 3, wh);
      ctx.fillRect(wx, wy + wh * 0.46, ww, 3);

      // Projecting concrete window sill + drop shadow
      ctx.fillStyle = opts.trimHex;
      ctx.fillRect(wx - 7, wy + wh + 2, ww + 14, 6);
      ctx.fillStyle = 'rgba(0, 0, 0, 0.28)';
      ctx.fillRect(wx - 5, wy + wh + 8, ww + 10, 4);

      // Occasional exterior window AC unit sitting on sill
      if (!lit && Math.random() < 0.16 && ww >= 26) {
        const acW = Math.min(22, ww * 0.44);
        ctx.fillStyle = '#8b939c';
        ctx.fillRect(wx + ww - acW - 2, wy + wh - 11, acW, 13);
        ctx.fillStyle = '#2c323b';
        ctx.fillRect(wx + ww - acW + 1, wy + wh - 8, acW - 6, 8);
      }
    }
  }

  // Ground-floor recessed shopfront display windows, mullions & transom panels
  for (let c = 0; c < opts.windowCols; c++) {
    const sx = c * colW + colW * 0.12;
    const sw = colW * 0.76;
    ctx.fillStyle = '#151b22';
    ctx.fillRect(sx, 424, sw, 82);
    const shopGrad = ctx.createLinearGradient(sx, 429, sx, 492);
    shopGrad.addColorStop(0, '#2a3a4a');
    shopGrad.addColorStop(1, '#141c24');
    ctx.fillStyle = shopGrad;
    ctx.fillRect(sx + 5, 429, sw - 10, 56);
    // Storefront transom bar & metallic kickplate
    ctx.fillStyle = '#38424d';
    ctx.fillRect(sx + 4, 444, sw - 8, 3);
    ctx.fillStyle = '#4e555e';
    ctx.fillRect(sx + 4, 488, sw - 8, 16);
  }

  // Subtle rainwater weathering & grime streaking from roof edge
  const grime = ctx.createLinearGradient(0, 0, 0, 108);
  grime.addColorStop(0, 'rgba(12, 14, 18, 0.36)');
  grime.addColorStop(1, 'rgba(12, 14, 18, 0)');
  ctx.fillStyle = grime;
  ctx.fillRect(0, 0, 512, 108);

  return finalizeTexture(canvas, anisotropy);
}

function createConcreteFloorTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#6c7177';
  ctx.fillRect(0, 0, 512, 512);
  addGrain(ctx, 512, 512, 3400, 0.07);

  for (let i = 0; i < 8; i++) {
    const gx = Math.random() * 512;
    const gy = Math.random() * 512;
    const r = 40 + Math.random() * 78;
    const g = ctx.createRadialGradient(gx, gy, 4, gx, gy, r);
    g.addColorStop(0, 'rgba(30, 33, 36, 0.24)');
    g.addColorStop(1, 'rgba(30, 33, 36, 0)');
    ctx.fillStyle = g;
    ctx.fillRect(gx - r, gy - r, r * 2, r * 2);
  }

  ctx.strokeStyle = 'rgba(36, 39, 44, 0.72)';
  ctx.lineWidth = 4;
  ctx.strokeRect(2, 2, 508, 508);
  ctx.lineWidth = 2;
  ctx.beginPath();
  ctx.moveTo(256, 0);
  ctx.lineTo(256, 512);
  ctx.moveTo(0, 256);
  ctx.lineTo(512, 256);
  ctx.stroke();

  return finalizeTexture(canvas, anisotropy);
}

function createConcreteWallTexture(baseHex: string, stripeHex: string, anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = baseHex;
  ctx.fillRect(0, 0, 512, 512);
  addGrain(ctx, 512, 512, 3200, 0.075);

  ctx.strokeStyle = 'rgba(18, 22, 26, 0.45)';
  ctx.lineWidth = 3;
  for (let y = 128; y < 512; y += 128) {
    ctx.beginPath();
    ctx.moveTo(0, y);
    ctx.lineTo(512, y);
    ctx.stroke();
  }

  ctx.fillStyle = 'rgba(18, 22, 26, 0.65)';
  for (let y = 64; y < 512; y += 128) {
    for (let x = 64; x < 512; x += 128) {
      ctx.beginPath();
      ctx.arc(x, y, 5, 0, Math.PI * 2);
      ctx.fill();
    }
  }

  ctx.fillStyle = stripeHex;
  ctx.fillRect(0, 356, 512, 24);

  const drip = ctx.createLinearGradient(0, 0, 0, 108);
  drip.addColorStop(0, 'rgba(12, 15, 18, 0.36)');
  drip.addColorStop(1, 'rgba(12, 15, 18, 0)');
  ctx.fillStyle = drip;
  ctx.fillRect(0, 0, 512, 108);

  return finalizeTexture(canvas, anisotropy);
}

function createShippingContainerTexture(baseHex: string, darkHex: string, accentHex: string, anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = baseHex;
  ctx.fillRect(0, 0, 512, 512);

  for (let x = 0; x < 512; x += 24) {
    ctx.fillStyle = darkHex;
    ctx.fillRect(x, 28, 10, 456);
    ctx.fillStyle = 'rgba(255,255,255,0.08)';
    ctx.fillRect(x + 10, 28, 4, 456);
  }

  ctx.fillStyle = darkHex;
  ctx.fillRect(0, 0, 512, 30);
  ctx.fillRect(0, 482, 512, 30);

  ctx.fillStyle = accentHex;
  ctx.fillRect(36, 114, 118, 14);
  ctx.fillRect(36, 138, 72, 8);

  addGrain(ctx, 512, 512, 2400, 0.065);

  const rust = ctx.createLinearGradient(0, 415, 0, 512);
  rust.addColorStop(0, 'rgba(84, 42, 22, 0)');
  rust.addColorStop(1, 'rgba(84, 42, 22, 0.4)');
  ctx.fillStyle = rust;
  ctx.fillRect(0, 415, 512, 97);

  return finalizeTexture(canvas, anisotropy);
}

function createSandbagTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#8b7d65';
  ctx.fillRect(0, 0, 512, 512);

  const rowH = 64;
  for (let row = 0; row < 8; row++) {
    const offset = (row % 2) * 64;
    for (let x = -64; x < 576; x += 128) {
      const shade = 0.92 + Math.random() * 0.14;
      const r = Math.round(142 * shade);
      const g = Math.round(127 * shade);
      const b = Math.round(101 * shade);
      ctx.fillStyle = `rgb(${r},${g},${b})`;
      ctx.beginPath();
      ctx.roundRect(x + offset + 3, row * rowH + 4, 122, rowH - 8, 18);
      ctx.fill();
      ctx.strokeStyle = 'rgba(42, 36, 26, 0.65)';
      ctx.lineWidth = 3;
      ctx.stroke();
    }
  }
  addGrain(ctx, 512, 512, 2600, 0.08);
  return finalizeTexture(canvas, anisotropy);
}

function createWoodCrateTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(256, 256);
  ctx.fillStyle = '#7c5d3b';
  ctx.fillRect(0, 0, 256, 256);
  ctx.strokeStyle = '#4a3620';
  ctx.lineWidth = 4;
  for (let y = 0; y < 256; y += 42) {
    ctx.beginPath();
    ctx.moveTo(0, y);
    ctx.lineTo(256, y);
    ctx.stroke();
  }
  ctx.lineWidth = 18;
  ctx.strokeStyle = '#62472b';
  ctx.strokeRect(9, 9, 238, 238);
  ctx.beginPath();
  ctx.moveTo(18, 18);
  ctx.lineTo(238, 238);
  ctx.stroke();
  addGrain(ctx, 256, 256, 1200, 0.07);
  return finalizeTexture(canvas, anisotropy);
}

function createBarricadeWoodTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 256);
  ctx.fillStyle = '#735434';
  ctx.fillRect(0, 0, 512, 256);

  // Horizontal rough-sawn planks
  for (let y = 0; y < 256; y += 64) {
    ctx.fillStyle = y % 128 === 0 ? '#7f5e3b' : '#694c2f';
    ctx.fillRect(0, y, 512, 60);
    ctx.fillStyle = '#2d1f12';
    ctx.fillRect(0, y + 60, 512, 4);
  }

  // Painted black & amber roadblock hazard stripe across top plank
  ctx.save();
  ctx.beginPath();
  ctx.rect(0, 8, 512, 46);
  ctx.clip();
  ctx.fillStyle = '#d97706';
  ctx.fillRect(0, 8, 512, 46);
  ctx.fillStyle = '#18181b';
  for (let x = -64; x < 576; x += 64) {
    ctx.beginPath();
    ctx.moveTo(x, 8);
    ctx.lineTo(x + 28, 8);
    ctx.lineTo(x + 4, 54);
    ctx.lineTo(x - 24, 54);
    ctx.closePath();
    ctx.fill();
  }
  ctx.restore();

  addGrain(ctx, 512, 256, 2200, 0.09);
  return finalizeTexture(canvas, anisotropy);
}

function createDumpsterSteelTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(256, 256);
  ctx.fillStyle = '#294032';
  ctx.fillRect(0, 0, 256, 256);

  // Ribbed industrial steel panels
  for (let x = 12; x < 248; x += 32) {
    ctx.fillStyle = 'rgba(0, 0, 0, 0.28)';
    ctx.fillRect(x, 24, 8, 208);
    ctx.fillStyle = 'rgba(255, 255, 255, 0.07)';
    ctx.fillRect(x + 8, 24, 4, 208);
  }
  // Top steel lip + rust grime at bottom
  ctx.fillStyle = '#18241d';
  ctx.fillRect(0, 0, 256, 20);
  const rust = ctx.createLinearGradient(0, 180, 0, 256);
  rust.addColorStop(0, 'rgba(92, 44, 20, 0)');
  rust.addColorStop(1, 'rgba(92, 44, 20, 0.52)');
  ctx.fillStyle = rust;
  ctx.fillRect(0, 180, 256, 76);

  // Yellow side warning stencil
  ctx.fillStyle = 'rgba(234, 179, 8, 0.65)';
  ctx.fillRect(88, 92, 80, 12);
  ctx.fillRect(104, 112, 48, 7);

  addGrain(ctx, 256, 256, 1600, 0.08);
  return finalizeTexture(canvas, anisotropy);
}

function createIndustrialTankTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#9aa1a8';
  ctx.fillRect(0, 0, 512, 512);
  addGrain(ctx, 512, 512, 2600, 0.07);

  ctx.strokeStyle = 'rgba(40, 45, 52, 0.45)';
  ctx.lineWidth = 3;
  for (let y = 128; y < 512; y += 128) {
    ctx.beginPath();
    ctx.moveTo(0, y);
    ctx.lineTo(512, y);
    ctx.stroke();
  }
  ctx.fillStyle = '#991b1b';
  ctx.fillRect(0, 196, 512, 54);
  ctx.fillStyle = '#f59e0b';
  ctx.fillRect(0, 250, 512, 12);

  const grime = ctx.createLinearGradient(0, 0, 0, 120);
  grime.addColorStop(0, 'rgba(30, 26, 22, 0.4)');
  grime.addColorStop(1, 'rgba(30, 26, 22, 0)');
  ctx.fillStyle = grime;
  ctx.fillRect(0, 0, 512, 120);
  return finalizeTexture(canvas, anisotropy);
}

function createWarehouseSidingTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#4e565f';
  ctx.fillRect(0, 0, 512, 512);

  for (let x = 0; x < 512; x += 16) {
    ctx.fillStyle = 'rgba(20, 24, 30, 0.25)';
    ctx.fillRect(x, 0, 6, 512);
    ctx.fillStyle = 'rgba(255, 255, 255, 0.06)';
    ctx.fillRect(x + 6, 0, 3, 512);
  }
  ctx.fillStyle = '#6c7278';
  ctx.fillRect(0, 390, 512, 122);
  ctx.fillStyle = '#d97706';
  ctx.fillRect(0, 378, 512, 12);
  addGrain(ctx, 512, 512, 2200, 0.06);
  return finalizeTexture(canvas, anisotropy);
}

function createCatwalkSteelTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#383f49';
  ctx.fillRect(0, 0, 512, 512);

  ctx.strokeStyle = '#232830';
  ctx.lineWidth = 4;
  for (let i = -512; i < 1024; i += 32) {
    ctx.beginPath();
    ctx.moveTo(i, 0);
    ctx.lineTo(i + 512, 512);
    ctx.stroke();
    ctx.beginPath();
    ctx.moveTo(i, 512);
    ctx.lineTo(i + 512, 0);
    ctx.stroke();
  }

  ctx.fillStyle = '#d97706';
  ctx.fillRect(0, 0, 24, 512);
  ctx.fillRect(488, 0, 24, 512);
  ctx.fillStyle = '#18181b';
  for (let y = 0; y < 512; y += 48) {
    ctx.fillRect(0, y, 24, 24);
    ctx.fillRect(488, y + 12, 24, 24);
  }
  return finalizeTexture(canvas, anisotropy);
}

function createRampSteelTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#474f59';
  ctx.fillRect(0, 0, 512, 512);
  addGrain(ctx, 512, 512, 1800, 0.06);

  ctx.fillStyle = '#b45309';
  ctx.fillRect(0, 0, 32, 512);
  ctx.fillRect(480, 0, 32, 512);

  ctx.fillStyle = 'rgba(20, 24, 30, 0.35)';
  for (let y = 0; y < 512; y += 24) {
    ctx.fillRect(36, y, 440, 6);
  }

  ctx.strokeStyle = 'rgba(245, 158, 11, 0.55)';
  ctx.lineWidth = 12;
  ctx.lineCap = 'round';
  ctx.lineJoin = 'round';
  for (let y = 110; y <= 460; y += 135) {
    ctx.beginPath();
    ctx.moveTo(145, y + 36);
    ctx.lineTo(256, y - 22);
    ctx.lineTo(367, y + 36);
    ctx.stroke();
  }
  return finalizeTexture(canvas, anisotropy);
}

function createCanyonRockTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#5c5346';
  ctx.fillRect(0, 0, 512, 512);

  const strata = ['#685e4e', '#4d463c', '#746755', '#534a3e', '#625748'];
  for (let y = 0; y < 512; y += 32) {
    ctx.fillStyle = strata[(y / 32) % strata.length];
    ctx.fillRect(0, y, 512, 30);
  }
  addGrain(ctx, 512, 512, 5000, 0.13);
  return finalizeTexture(canvas, anisotropy);
}

function createDirtGroundTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#565044';
  ctx.fillRect(0, 0, 512, 512);
  for (let i = 0; i < 16; i++) {
    const x = Math.random() * 512;
    const y = Math.random() * 512;
    const r = 35 + Math.random() * 70;
    const g = ctx.createRadialGradient(x, y, 4, x, y, r);
    g.addColorStop(0, i % 2 === 0 ? 'rgba(116, 102, 82, 0.35)' : 'rgba(42, 38, 30, 0.35)');
    g.addColorStop(1, 'rgba(0,0,0,0)');
    ctx.fillStyle = g;
    ctx.fillRect(x - r, y - r, r * 2, r * 2);
  }
  addGrain(ctx, 512, 512, 4200, 0.1);
  return finalizeTexture(canvas, anisotropy);
}

function createHelipadTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#2c323a';
  ctx.fillRect(0, 0, 512, 512);
  addGrain(ctx, 512, 512, 2400, 0.06);

  ctx.strokeStyle = '#eab308';
  ctx.lineWidth = 14;
  ctx.beginPath();
  ctx.arc(256, 256, 200, 0, Math.PI * 2);
  ctx.stroke();

  ctx.strokeStyle = 'rgba(248, 250, 252, 0.72)';
  ctx.lineWidth = 6;
  ctx.beginPath();
  ctx.arc(256, 256, 152, 0, Math.PI * 2);
  ctx.stroke();

  ctx.fillStyle = '#f8fafc';
  ctx.fillRect(168, 138, 36, 236);
  ctx.fillRect(308, 138, 36, 236);
  ctx.fillRect(168, 238, 176, 36);

  return finalizeTexture(canvas, anisotropy);
}

function createContactShadowTexture(): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(128, 128);
  const grad = ctx.createRadialGradient(64, 64, 6, 64, 64, 60);
  grad.addColorStop(0, 'rgba(8, 10, 14, 0.75)');
  grad.addColorStop(0.55, 'rgba(8, 10, 14, 0.32)');
  grad.addColorStop(1, 'rgba(8, 10, 14, 0)');
  ctx.fillStyle = grad;
  ctx.fillRect(0, 0, 128, 128);
  const tex = new THREE.CanvasTexture(canvas);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function createTacticalSkyTexture(): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(1024, 512);
  const grad = ctx.createLinearGradient(0, 0, 0, 512);
  grad.addColorStop(0.0, '#192636');
  grad.addColorStop(0.28, '#364d66');
  grad.addColorStop(0.48, '#738898');
  grad.addColorStop(0.58, '#c8b295');
  grad.addColorStop(0.68, '#978571');
  grad.addColorStop(1.0, '#3e3933');
  ctx.fillStyle = grad;
  ctx.fillRect(0, 0, 1024, 512);

  const sunGrad = ctx.createRadialGradient(710, 265, 10, 710, 265, 230);
  sunGrad.addColorStop(0, 'rgba(255, 234, 188, 0.94)');
  sunGrad.addColorStop(0.28, 'rgba(244, 184, 114, 0.44)');
  sunGrad.addColorStop(1, 'rgba(244, 184, 114, 0)');
  ctx.fillStyle = sunGrad;
  ctx.fillRect(460, 40, 500, 420);

  const clouds: [number, number, number, number, string][] = [
    [160, 165, 210, 28, 'rgba(210, 218, 228, 0.22)'],
    [480, 145, 250, 34, 'rgba(185, 195, 208, 0.24)'],
    [820, 175, 205, 26, 'rgba(235, 215, 190, 0.26)'],
    [320, 220, 225, 24, 'rgba(155, 165, 178, 0.25)'],
    [660, 210, 190, 22, 'rgba(240, 210, 175, 0.28)'],
    [940, 235, 150, 18, 'rgba(175, 182, 192, 0.22)'],
  ];
  for (const [cx, cy, rx, ry, fill] of clouds) {
    ctx.fillStyle = fill;
    ctx.beginPath();
    ctx.ellipse(cx, cy, rx, ry, 0, 0, Math.PI * 2);
    ctx.fill();
  }

  const tex = new THREE.CanvasTexture(canvas);
  tex.colorSpace = THREE.SRGBColorSpace;
  tex.mapping = THREE.EquirectangularReflectionMapping;
  return tex;
}

function createSnowGroundTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#d7e2ec';
  ctx.fillRect(0, 0, 512, 512);

  // Wind-sculpted snow drifts in pale glacial blue-grey
  for (let i = 0; i < 18; i++) {
    const gx = Math.random() * 512;
    const gy = Math.random() * 512;
    const rx = 55 + Math.random() * 110;
    const ry = 18 + Math.random() * 34;
    const g = ctx.createRadialGradient(gx, gy, 4, gx, gy, rx);
    g.addColorStop(0, i % 2 === 0 ? 'rgba(176, 198, 218, 0.34)' : 'rgba(248, 252, 255, 0.42)');
    g.addColorStop(1, 'rgba(215, 226, 236, 0)');
    ctx.fillStyle = g;
    ctx.save();
    ctx.translate(gx, gy);
    ctx.scale(1, ry / rx);
    ctx.beginPath();
    ctx.arc(0, 0, rx, 0, Math.PI * 2);
    ctx.fill();
    ctx.restore();
  }

  addGrain(ctx, 512, 512, 4600, 0.055);
  return finalizeTexture(canvas, anisotropy);
}

function createSnowRoadTexture(anisotropy: number, horizontal = false): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#8b97a4';
  ctx.fillRect(0, 0, 512, 512);
  addGrain(ctx, 512, 512, 3800, 0.08);

  if (horizontal) {
    ctx.save();
    ctx.translate(256, 256);
    ctx.rotate(Math.PI / 2);
    ctx.translate(-256, -256);
  }

  // Packed slushy snow edges along road shoulders
  ctx.fillStyle = 'rgba(222, 232, 242, 0.85)';
  ctx.fillRect(0, 0, 54, 512);
  ctx.fillRect(458, 0, 54, 512);

  // Heavy military convoy tread ruts
  ctx.fillStyle = 'rgba(54, 62, 72, 0.48)';
  ctx.fillRect(102, 0, 74, 512);
  ctx.fillRect(336, 0, 74, 512);

  // Subtle icy slush sheen down center
  ctx.fillStyle = 'rgba(196, 214, 228, 0.32)';
  ctx.fillRect(198, 0, 116, 512);

  // Faded red/orange arctic route markers on road shoulder
  ctx.fillStyle = 'rgba(220, 68, 52, 0.72)';
  ctx.fillRect(54, 48, 8, 96);
  ctx.fillRect(54, 296, 8, 96);
  ctx.fillRect(450, 48, 8, 96);
  ctx.fillRect(450, 296, 8, 96);

  if (horizontal) {
    ctx.restore();
  }

  return finalizeTexture(canvas, anisotropy);
}

function createFrozenIceTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  const grad = ctx.createLinearGradient(0, 0, 512, 512);
  grad.addColorStop(0, '#6a9db8');
  grad.addColorStop(0.5, '#86b8d2');
  grad.addColorStop(1, '#5d8eab');
  ctx.fillStyle = grad;
  ctx.fillRect(0, 0, 512, 512);

  // Frost patches
  for (let i = 0; i < 14; i++) {
    const x = Math.random() * 512;
    const y = Math.random() * 512;
    const r = 36 + Math.random() * 88;
    const g = ctx.createRadialGradient(x, y, 4, x, y, r);
    g.addColorStop(0, 'rgba(224, 242, 254, 0.42)');
    g.addColorStop(1, 'rgba(224, 242, 254, 0)');
    ctx.fillStyle = g;
    ctx.fillRect(x - r, y - r, r * 2, r * 2);
  }

  // Sharp pressure fractures in thick river ice
  ctx.strokeStyle = 'rgba(240, 249, 255, 0.7)';
  ctx.lineWidth = 2;
  ctx.beginPath();
  ctx.moveTo(40, 20);
  ctx.lineTo(148, 128);
  ctx.lineTo(295, 190);
  ctx.lineTo(440, 310);
  ctx.moveTo(148, 128);
  ctx.lineTo(110, 290);
  ctx.lineTo(190, 465);
  ctx.moveTo(295, 190);
  ctx.lineTo(465, 95);
  ctx.stroke();

  addGrain(ctx, 512, 512, 2400, 0.05);
  return finalizeTexture(canvas, anisotropy);
}

function createArcticBunkerTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#737d87';
  ctx.fillRect(0, 0, 512, 512);
  addGrain(ctx, 512, 512, 3400, 0.08);

  // Reinforced Soviet concrete precast panel seams
  ctx.strokeStyle = 'rgba(24, 30, 38, 0.55)';
  ctx.lineWidth = 4;
  for (let y = 128; y < 512; y += 128) {
    ctx.beginPath();
    ctx.moveTo(0, y);
    ctx.lineTo(512, y);
    ctx.stroke();
  }
  for (let x = 256; x < 512; x += 256) {
    ctx.beginPath();
    ctx.moveTo(x, 0);
    ctx.lineTo(x, 512);
    ctx.stroke();
  }

  // Crimson & white Siberian outpost military stencil band
  ctx.fillStyle = '#991b1b';
  ctx.fillRect(0, 340, 512, 28);
  ctx.fillStyle = '#e2e8f0';
  ctx.fillRect(0, 368, 512, 10);

  // Snow & frost crust along top roof overhang & bottom snowdrift
  const topFrost = ctx.createLinearGradient(0, 0, 0, 74);
  topFrost.addColorStop(0, 'rgba(236, 244, 252, 0.85)');
  topFrost.addColorStop(1, 'rgba(236, 244, 252, 0)');
  ctx.fillStyle = topFrost;
  ctx.fillRect(0, 0, 512, 74);

  const botDrift = ctx.createLinearGradient(0, 420, 0, 512);
  botDrift.addColorStop(0, 'rgba(220, 232, 244, 0)');
  botDrift.addColorStop(1, 'rgba(220, 232, 244, 0.72)');
  ctx.fillStyle = botDrift;
  ctx.fillRect(0, 420, 512, 92);

  return finalizeTexture(canvas, anisotropy);
}

function createArcticHangarTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#475563';
  ctx.fillRect(0, 0, 512, 512);

  for (let x = 0; x < 512; x += 18) {
    ctx.fillStyle = 'rgba(15, 23, 34, 0.3)';
    ctx.fillRect(x, 0, 7, 512);
    ctx.fillStyle = 'rgba(226, 238, 248, 0.1)';
    ctx.fillRect(x + 7, 0, 3, 512);
  }

  // High-visibility Arctic orange/red safety stripe
  ctx.fillStyle = '#c2410c';
  ctx.fillRect(0, 368, 512, 22);
  ctx.fillStyle = '#e2e8f0';
  ctx.fillRect(0, 390, 512, 122);

  addGrain(ctx, 512, 512, 2400, 0.065);
  return finalizeTexture(canvas, anisotropy);
}

function createPlazaStoneTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#7d7a72';
  ctx.fillRect(0, 0, 512, 512);
  const blockW = 64;
  const blockH = 64;
  for (let row = 0; row < 8; row++) {
    for (let col = 0; col < 8; col++) {
      const alt = (row + col) % 2 === 0;
      const tone = alt ? 128 : 114;
      const jitter = Math.floor((Math.random() - 0.5) * 14);
      ctx.fillStyle = `rgb(${tone + jitter + 4},${tone + jitter},${tone + jitter - 5})`;
      ctx.fillRect(col * blockW + 2, row * blockH + 2, blockW - 4, blockH - 4);
    }
  }
  ctx.strokeStyle = 'rgba(34, 32, 30, 0.55)';
  ctx.lineWidth = 3;
  for (let i = 0; i <= 512; i += 64) {
    ctx.beginPath();
    ctx.moveTo(i, 0);
    ctx.lineTo(i, 512);
    ctx.moveTo(0, i);
    ctx.lineTo(512, i);
    ctx.stroke();
  }
  addGrain(ctx, 512, 512, 3000, 0.075);
  return finalizeTexture(canvas, anisotropy);
}

function createCautionStripeTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(256, 256);
  ctx.fillStyle = '#eab308';
  ctx.fillRect(0, 0, 256, 256);
  ctx.fillStyle = '#18181b';
  for (let i = -256; i < 512; i += 48) {
    ctx.beginPath();
    ctx.moveTo(i, 0);
    ctx.lineTo(i + 24, 0);
    ctx.lineTo(i + 24 - 256, 256);
    ctx.lineTo(i - 256, 256);
    ctx.closePath();
    ctx.fill();
  }
  addGrain(ctx, 256, 256, 1200, 0.08);
  return finalizeTexture(canvas, anisotropy);
}

function createDesertSandTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#c8a373';
  ctx.fillRect(0, 0, 512, 512);
  // Wind-rippled sand dunes & warm ochre mineral pockets
  for (let y = 0; y < 512; y += 16) {
    const wave = Math.sin(y * 0.08) * 14;
    const grad = ctx.createLinearGradient(0, y, 0, y + 16);
    grad.addColorStop(0, 'rgba(232, 200, 152, 0.28)');
    grad.addColorStop(0.55, 'rgba(164, 122, 74, 0.14)');
    grad.addColorStop(1, 'rgba(128, 92, 54, 0.24)');
    ctx.fillStyle = grad;
    ctx.fillRect(0, y + wave * 0.15, 512, 16);
  }
  for (let i = 0; i < 16; i++) {
    const x = Math.random() * 512;
    const y = Math.random() * 512;
    const r = 38 + Math.random() * 84;
    const g = ctx.createRadialGradient(x, y, 4, x, y, r);
    g.addColorStop(0, i % 2 === 0 ? 'rgba(182, 134, 82, 0.34)' : 'rgba(238, 208, 162, 0.3)');
    g.addColorStop(1, 'rgba(200, 163, 115, 0)');
    ctx.fillStyle = g;
    ctx.fillRect(x - r, y - r, r * 2, r * 2);
  }
  addGrain(ctx, 512, 512, 4800, 0.09);
  return finalizeTexture(canvas, anisotropy);
}

function createSandstoneWallTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#b98f61';
  ctx.fillRect(0, 0, 512, 512);
  const rowH = 48;
  for (let row = 0; row < 11; row++) {
    const offset = (row % 2) * 56;
    for (let x = -64; x < 576; x += 112) {
      const shade = 0.88 + Math.random() * 0.22;
      const r = Math.min(255, Math.round(186 * shade));
      const g = Math.min(255, Math.round(142 * shade));
      const b = Math.min(255, Math.round(95 * shade));
      ctx.fillStyle = `rgb(${r},${g},${b})`;
      ctx.fillRect(x + offset + 2, row * rowH + 2, 108, rowH - 4);
      ctx.strokeStyle = 'rgba(72, 48, 28, 0.42)';
      ctx.lineWidth = 2;
      ctx.strokeRect(x + offset + 2, row * rowH + 2, 108, rowH - 4);
    }
  }
  // Sun-bleached horizontal sandstone relief band
  ctx.fillStyle = 'rgba(232, 202, 158, 0.36)';
  ctx.fillRect(0, 344, 512, 24);
  ctx.fillStyle = 'rgba(92, 54, 28, 0.42)';
  ctx.fillRect(0, 368, 512, 8);
  addGrain(ctx, 512, 512, 3600, 0.085);
  return finalizeTexture(canvas, anisotropy);
}

function createCanyonCliffTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#9c6642';
  ctx.fillRect(0, 0, 512, 512);
  const bands = ['#a97149', '#8a5434', '#bf8859', '#7d4a2d', '#b47a4e', '#945d3b'];
  for (let y = 0; y < 512; y += 24) {
    ctx.fillStyle = bands[(y / 24) % bands.length];
    ctx.fillRect(0, y, 512, 23);
    ctx.fillStyle = 'rgba(42, 20, 10, 0.28)';
    ctx.fillRect(0, y + 22, 512, 2);
  }
  // Vertical erosion fissures
  ctx.strokeStyle = 'rgba(48, 24, 12, 0.38)';
  ctx.lineWidth = 2.5;
  for (let i = 0; i < 12; i++) {
    let x = 24 + i * 42;
    ctx.beginPath();
    ctx.moveTo(x, 0);
    for (let y = 64; y <= 512; y += 64) {
      x += (Math.random() - 0.5) * 18;
      ctx.lineTo(x, y);
    }
    ctx.stroke();
  }
  addGrain(ctx, 512, 512, 5200, 0.12);
  return finalizeTexture(canvas, anisotropy);
}

function createDesertRoadTexture(anisotropy: number, horizontal = false): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#53493e';
  ctx.fillRect(0, 0, 512, 512);
  addGrain(ctx, 512, 512, 4000, 0.09);

  if (horizontal) {
    ctx.save();
    ctx.translate(256, 256);
    ctx.rotate(Math.PI / 2);
    ctx.translate(-256, -256);
  }

  // Windblown sand encroaching over road shoulders
  const leftSand = ctx.createLinearGradient(0, 0, 88, 0);
  leftSand.addColorStop(0, 'rgba(202, 165, 118, 0.92)');
  leftSand.addColorStop(1, 'rgba(202, 165, 118, 0)');
  ctx.fillStyle = leftSand;
  ctx.fillRect(0, 0, 88, 512);

  const rightSand = ctx.createLinearGradient(424, 0, 512, 0);
  rightSand.addColorStop(0, 'rgba(202, 165, 118, 0)');
  rightSand.addColorStop(1, 'rgba(202, 165, 118, 0.92)');
  ctx.fillStyle = rightSand;
  ctx.fillRect(424, 0, 88, 512);

  // Armored convoy tire tracks
  ctx.fillStyle = 'rgba(34, 28, 22, 0.34)';
  ctx.fillRect(108, 0, 72, 512);
  ctx.fillRect(332, 0, 72, 512);

  // Sun-faded amber highway center dashes
  ctx.fillStyle = 'rgba(230, 168, 58, 0.68)';
  ctx.fillRect(249, 28, 14, 164);
  ctx.fillRect(249, 294, 14, 164);

  if (horizontal) {
    ctx.restore();
  }
  return finalizeTexture(canvas, anisotropy);
}

function createDamConcreteTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#9b9182';
  ctx.fillRect(0, 0, 512, 512);
  addGrain(ctx, 512, 512, 3600, 0.08);
  // Tall vertical poured-concrete spillway monolith joints
  ctx.strokeStyle = 'rgba(38, 34, 28, 0.5)';
  ctx.lineWidth = 4;
  for (let x = 128; x < 512; x += 128) {
    ctx.beginPath();
    ctx.moveTo(x, 0);
    ctx.lineTo(x, 512);
    ctx.stroke();
  }
  // Horizontal formwork tiers
  ctx.lineWidth = 2;
  for (let y = 64; y < 512; y += 64) {
    ctx.beginPath();
    ctx.moveTo(0, y);
    ctx.lineTo(512, y);
    ctx.stroke();
  }
  // Water mineral staining near lower dam base
  const stain = ctx.createLinearGradient(0, 340, 0, 512);
  stain.addColorStop(0, 'rgba(42, 46, 40, 0)');
  stain.addColorStop(1, 'rgba(38, 44, 36, 0.52)');
  ctx.fillStyle = stain;
  ctx.fillRect(0, 340, 512, 172);
  return finalizeTexture(canvas, anisotropy);
}

function createSolarPanelTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(256, 256);
  ctx.fillStyle = '#0f2544';
  ctx.fillRect(0, 0, 256, 256);
  // Photovoltaic cell grid with silvery busbars
  for (let row = 0; row < 4; row++) {
    for (let col = 0; col < 4; col++) {
      ctx.fillStyle = (row + col) % 2 === 0 ? '#122e56' : '#0d2342';
      ctx.fillRect(col * 64 + 3, row * 64 + 3, 58, 58);
      ctx.fillStyle = 'rgba(148, 197, 255, 0.22)';
      ctx.fillRect(col * 64 + 20, row * 64 + 3, 2, 58);
      ctx.fillRect(col * 64 + 42, row * 64 + 3, 2, 58);
    }
  }
  ctx.strokeStyle = '#94a3b8';
  ctx.lineWidth = 4;
  ctx.strokeRect(2, 2, 252, 252);
  return finalizeTexture(canvas, anisotropy);
}

function createCitadelTileTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = '#b49670';
  ctx.fillRect(0, 0, 512, 512);
  for (let row = 0; row < 8; row++) {
    for (let col = 0; col < 8; col++) {
      const warm = (row + col) % 2 === 0;
      ctx.fillStyle = warm ? '#c1a279' : '#a78762';
      ctx.fillRect(col * 64 + 2, row * 64 + 2, 60, 60);
    }
  }
  // Geometric inlaid terracotta diamond border motif
  ctx.strokeStyle = 'rgba(138, 66, 36, 0.55)';
  ctx.lineWidth = 4;
  ctx.strokeRect(16, 16, 480, 480);
  addGrain(ctx, 512, 512, 2800, 0.08);
  return finalizeTexture(canvas, anisotropy);
}

function createOchrePlasterFacadeTexture(anisotropy: number): THREE.CanvasTexture {
  return createBuildingFacadeTexture(
    {
      wallHex: '#c69a68',
      trimHex: '#8d643d',
      groundHex: '#7d5a3b',
      brickLines: false,
      windowCols: 4,
      windowRows: 3,
      warmLitChance: 0.26,
    },
    anisotropy,
  );
}

export function createLevelTextures(maxAnisotropy: number): LevelTextures {
  const base = {
    asphalt: createAsphaltTexture(maxAnisotropy, false),
    asphaltEW: createAsphaltTexture(maxAnisotropy, true),
    asphaltIntersection: createAsphaltIntersectionTexture(maxAnisotropy),
    sidewalk: createSidewalkTexture(maxAnisotropy),
    concreteFloor: createConcreteFloorTexture(maxAnisotropy),
    concreteWall: createConcreteWallTexture('#82888f', 'rgba(217, 119, 6, 0.72)', maxAnisotropy),
    bunkerDark: createConcreteWallTexture('#424952', 'rgba(180, 83, 9, 0.65)', maxAnisotropy),
    buildingBrick: createBuildingFacadeTexture(
      {
        wallHex: '#7a4b3a',
        trimHex: '#948b7e',
        groundHex: '#4f4c48',
        brickLines: true,
        windowCols: 4,
        windowRows: 3,
        warmLitChance: 0.22,
      },
      maxAnisotropy,
    ),
    buildingPlaster: createBuildingFacadeTexture(
      {
        wallHex: '#a3937a',
        trimHex: '#786e60',
        groundHex: '#5c554c',
        brickLines: false,
        windowCols: 4,
        windowRows: 3,
        warmLitChance: 0.16,
      },
      maxAnisotropy,
    ),
    buildingOffice: createBuildingFacadeTexture(
      {
        wallHex: '#626b75',
        trimHex: '#3f4750',
        groundHex: '#373e47',
        brickLines: false,
        windowCols: 5,
        windowRows: 4,
        warmLitChance: 0.28,
      },
      maxAnisotropy,
    ),
    containerOlive: createShippingContainerTexture('#4b5842', '#333d2d', 'rgba(234, 179, 8, 0.68)', maxAnisotropy),
    containerRust: createShippingContainerTexture('#7c3d2d', '#54271c', 'rgba(226, 232, 240, 0.55)', maxAnisotropy),
    containerNavy: createShippingContainerTexture('#2c4257', '#1c2b3a', 'rgba(245, 158, 11, 0.65)', maxAnisotropy),
    containerTan: createShippingContainerTexture('#8c7a5c', '#63563f', 'rgba(24, 24, 27, 0.55)', maxAnisotropy),
    catwalkSteel: createCatwalkSteelTexture(maxAnisotropy),
    rampSteel: createRampSteelTexture(maxAnisotropy),
    sandbag: createSandbagTexture(maxAnisotropy),
    crateWood: createWoodCrateTexture(maxAnisotropy),
    barricadeWood: createBarricadeWoodTexture(maxAnisotropy),
    dumpsterSteel: createDumpsterSteelTexture(maxAnisotropy),
    industrialTank: createIndustrialTankTexture(maxAnisotropy),
    warehouseSiding: createWarehouseSidingTexture(maxAnisotropy),
    canyonRock: createCanyonRockTexture(maxAnisotropy),
    dirtGround: createDirtGroundTexture(maxAnisotropy),
    helipad: createHelipadTexture(maxAnisotropy),
    contactShadow: createContactShadowTexture(),
    skyTexture: createTacticalSkyTexture(),
    snowGround: createSnowGroundTexture(maxAnisotropy),
    snowRoad: createSnowRoadTexture(maxAnisotropy, false),
    snowRoadEW: createSnowRoadTexture(maxAnisotropy, true),
    frozenIce: createFrozenIceTexture(maxAnisotropy),
    arcticBunker: createArcticBunkerTexture(maxAnisotropy),
    arcticHangar: createArcticHangarTexture(maxAnisotropy),
    plazaStone: createPlazaStoneTexture(maxAnisotropy),
    cautionStripe: createCautionStripeTexture(maxAnisotropy),
    desertSand: createDesertSandTexture(maxAnisotropy),
    sandstoneWall: createSandstoneWallTexture(maxAnisotropy),
    canyonCliff: createCanyonCliffTexture(maxAnisotropy),
    desertRoad: createDesertRoadTexture(maxAnisotropy, false),
    desertRoadEW: createDesertRoadTexture(maxAnisotropy, true),
    damConcrete: createDamConcreteTexture(maxAnisotropy),
    solarPanel: createSolarPanelTexture(maxAnisotropy),
    citadelTile: createCitadelTileTexture(maxAnisotropy),
    ochrePlaster: createOchrePlasterFacadeTexture(maxAnisotropy),
  };

  const pbrUniforms = createPbrEnvironmentUniforms();
  const pbrSets: Record<string, PbrTextureSet> = {};
  for (const [key, tex] of Object.entries(base)) {
    if (key === 'contactShadow' || key === 'skyTexture') continue;
    const isMetal =
      key.includes('Steel') ||
      key.includes('container') ||
      key === 'solarPanel' ||
      key === 'industrialTank';
    pbrSets[key] = derivePbrSetFromCanvas(tex, maxAnisotropy, {
      baseRoughness: isMetal ? 0.42 : 0.78,
      baseMetalness: isMetal ? 0.65 : 0.04,
      normalStrength: 2.2,
    });
  }

  const trimSheet = createTrimSheetMaterial(maxAnisotropy, pbrUniforms);
  pbrSets.trimSheet = trimSheet.set;

  return {
    ...base,
    pbrSets,
    pbrUniforms,
    trimSheetMaterial: trimSheet.material,
    gpuMemoryMB: estimatePbrMemoryMB(pbrSets),
  };
}
