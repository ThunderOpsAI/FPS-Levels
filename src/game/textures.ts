import * as THREE from 'three';

export interface ArenaTextures {
  floorLight: THREE.CanvasTexture;
  floorDark: THREE.CanvasTexture;
  wallLight: THREE.CanvasTexture;
  wallDark: THREE.CanvasTexture;
  rampBlue: THREE.CanvasTexture;
  contactShadow: THREE.CanvasTexture;
  skyTexture: THREE.CanvasTexture;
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

function createTileTexture(
  baseHex: string,
  lineHex: string,
  accentHex: string,
  anisotropy: number,
): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);

  ctx.fillStyle = baseHex;
  ctx.fillRect(0, 0, 512, 512);

  // Subtle architectural concrete micro-grain
  for (let i = 0; i < 1800; i++) {
    const x = Math.random() * 512;
    const y = Math.random() * 512;
    const alpha = Math.random() * 0.04;
    ctx.fillStyle = Math.random() > 0.5 ? `rgba(255,255,255,${alpha})` : `rgba(0,0,0,${alpha})`;
    ctx.fillRect(x, y, 2, 2);
  }

  // Sub-grid seams (2x2 panels per tile)
  ctx.strokeStyle = lineHex;
  ctx.lineWidth = 4;
  ctx.strokeRect(2, 2, 508, 508);

  ctx.lineWidth = 2;
  ctx.beginPath();
  ctx.moveTo(256, 0);
  ctx.lineTo(256, 512);
  ctx.moveTo(0, 256);
  ctx.lineTo(512, 256);
  ctx.stroke();

  // Corner tech bolts / alignment ticks
  ctx.fillStyle = accentHex;
  const offsets = [16, 240, 272, 496];
  for (const ox of offsets) {
    for (const oy of offsets) {
      ctx.fillRect(ox - 3, oy - 3, 6, 6);
    }
  }

  return finalizeTexture(canvas, anisotropy);
}

function createWallTexture(
  baseHex: string,
  panelHex: string,
  seamHex: string,
  stripeHex: string,
  anisotropy: number,
): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);
  ctx.fillStyle = baseHex;
  ctx.fillRect(0, 0, 512, 512);

  // Inset architectural wall panels
  ctx.fillStyle = panelHex;
  ctx.fillRect(20, 24, 472, 200);
  ctx.fillRect(20, 288, 472, 200);

  // Clean horizontal mid-band
  ctx.fillStyle = stripeHex;
  ctx.fillRect(0, 242, 512, 28);

  // Crisp bevel seams
  ctx.strokeStyle = seamHex;
  ctx.lineWidth = 4;
  ctx.strokeRect(20, 24, 472, 200);
  ctx.strokeRect(20, 288, 472, 200);

  // Vertical technical divider
  ctx.lineWidth = 3;
  ctx.beginPath();
  ctx.moveTo(256, 24);
  ctx.lineTo(256, 224);
  ctx.moveTo(256, 288);
  ctx.lineTo(256, 488);
  ctx.stroke();

  return finalizeTexture(canvas, anisotropy);
}

function createRampTexture(anisotropy: number): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(512, 512);

  // Iconic Unity FPS Microgame Ramp_Blue finish
  ctx.fillStyle = '#2563eb';
  ctx.fillRect(0, 0, 512, 512);

  // Darker edge rails
  ctx.fillStyle = '#1e3a8a';
  ctx.fillRect(0, 0, 38, 512);
  ctx.fillRect(474, 0, 38, 512);

  // Subtle upward directional chevrons
  ctx.strokeStyle = 'rgba(224, 242, 254, 0.55)';
  ctx.lineWidth = 14;
  ctx.lineCap = 'round';
  ctx.lineJoin = 'round';
  for (let y = 90; y <= 460; y += 120) {
    ctx.beginPath();
    ctx.moveTo(120, y + 40);
    ctx.lineTo(256, y - 24);
    ctx.lineTo(392, y + 40);
    ctx.stroke();
  }

  // Grip treads
  ctx.fillStyle = 'rgba(15, 23, 42, 0.16)';
  for (let y = 0; y < 512; y += 32) {
    ctx.fillRect(44, y, 424, 6);
  }

  return finalizeTexture(canvas, anisotropy);
}

function createContactShadowTexture(): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(128, 128);
  const grad = ctx.createRadialGradient(64, 64, 6, 64, 64, 60);
  grad.addColorStop(0, 'rgba(10, 15, 28, 0.65)');
  grad.addColorStop(0.55, 'rgba(10, 15, 28, 0.28)');
  grad.addColorStop(1, 'rgba(10, 15, 28, 0)');
  ctx.fillStyle = grad;
  ctx.fillRect(0, 0, 128, 128);
  const tex = new THREE.CanvasTexture(canvas);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function createSkyTexture(): THREE.CanvasTexture {
  const [canvas, ctx] = makeCanvas(1024, 512);
  const grad = ctx.createLinearGradient(0, 0, 0, 512);
  // Crisp bright Unity FPS Microgame sunlit skybox palette
  grad.addColorStop(0.0, '#1e4e8c');
  grad.addColorStop(0.32, '#4a8fd4');
  grad.addColorStop(0.52, '#a6d0f5');
  grad.addColorStop(0.62, '#e2eef8');
  grad.addColorStop(0.76, '#cbd5e1');
  grad.addColorStop(1.0, '#64748b');
  ctx.fillStyle = grad;
  ctx.fillRect(0, 0, 1024, 512);

  // Soft warm solar glow in upper sky
  const sunGrad = ctx.createRadialGradient(260, 145, 8, 260, 145, 160);
  sunGrad.addColorStop(0, 'rgba(255, 250, 230, 0.95)');
  sunGrad.addColorStop(0.25, 'rgba(255, 238, 195, 0.45)');
  sunGrad.addColorStop(1, 'rgba(255, 238, 195, 0)');
  ctx.fillStyle = sunGrad;
  ctx.fillRect(80, 0, 380, 320);

  // Subtle high-altitude clouds
  ctx.fillStyle = 'rgba(255, 255, 255, 0.28)';
  const clouds = [
    [180, 210, 140, 22],
    [540, 180, 190, 26],
    [820, 225, 160, 20],
    [390, 245, 120, 16],
    [700, 150, 110, 14],
  ];
  for (const [cx, cy, rx, ry] of clouds) {
    ctx.beginPath();
    ctx.ellipse(cx, cy, rx, ry, 0, 0, Math.PI * 2);
    ctx.fill();
  }

  const tex = new THREE.CanvasTexture(canvas);
  tex.colorSpace = THREE.SRGBColorSpace;
  tex.mapping = THREE.EquirectangularReflectionMapping;
  return tex;
}

export function createArenaTextures(maxAnisotropy: number): ArenaTextures {
  return {
    floorLight: createTileTexture('#d8e0ea', '#94a3b8', '#64748b', maxAnisotropy),
    floorDark: createTileTexture('#475569', '#334155', '#94a3b8', maxAnisotropy),
    wallLight: createWallTexture('#e2e8f0', '#f1f5f9', '#94a3b8', '#cbd5e1', maxAnisotropy),
    wallDark: createWallTexture('#334155', '#475569', '#1e293b', '#0ea5e9', maxAnisotropy),
    rampBlue: createRampTexture(maxAnisotropy),
    contactShadow: createContactShadowTexture(),
    skyTexture: createSkyTexture(),
  };
}
