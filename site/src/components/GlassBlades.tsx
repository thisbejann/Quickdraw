import { useEffect, useRef, useState } from 'react';
import { outline } from './Blades';

const VIEW = 250; // Half the canvas, in Wheel units: 180 for the Wheel and the rest for its shadow.

/** Draws eight glass blades and returns the clean-up. The light follows the pointer. */
async function build(canvas: HTMLCanvasElement) {
  const [THREE, { RoomEnvironment }] = await Promise.all([import('three'), import('three/addons/environments/RoomEnvironment.js')]);
  const renderer = new THREE.WebGLRenderer({ canvas, alpha: true, antialias: true });
  renderer.setPixelRatio(Math.min(2, window.devicePixelRatio));
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = THREE.PCFSoftShadowMap;
  renderer.toneMapping = THREE.ACESFilmicToneMapping;

  const scene = new THREE.Scene();
  const room = new RoomEnvironment();
  const pmrem = new THREE.PMREMGenerator(renderer);
  const env = pmrem.fromScene(room, 0.04);
  scene.environment = env.texture;
  scene.environmentIntensity = 1.1;
  // A long lens, so the blades stay lined up with the icons drawn over them.
  const camera = new THREE.PerspectiveCamera(10, 1, 100, 5000);
  camera.position.z = VIEW / Math.tan((5 * Math.PI) / 180);

  const key = new THREE.DirectionalLight(0xffffff, 2.6);
  key.position.set(-190, 300, 330);
  key.castShadow = true;
  key.shadow.mapSize.set(1024, 1024);
  key.shadow.radius = 9;
  Object.assign(key.shadow.camera, { left: -VIEW, right: VIEW, top: VIEW, bottom: -VIEW, near: 50, far: 900 });
  const follow = new THREE.PointLight(0xe6eef5, 70000, 0, 2);
  follow.position.set(-60, 120, 130);
  const ground = new THREE.Mesh(new THREE.PlaneGeometry(VIEW * 2, VIEW * 2), new THREE.ShadowMaterial({ opacity: 0.25 }));
  ground.position.z = -14;
  ground.receiveShadow = true;
  scene.add(key, follow, ground);

  const glass = new THREE.MeshPhysicalMaterial({ color: 0x9fb4c2, roughness: 0.12, clearcoat: 0.7, clearcoatRoughness: 0.25, transparent: true, opacity: 0.2, depthFunc: THREE.LessDepth });
  const blades = Array.from({ length: 8 }, (_, i) => {
    const shape = new THREE.Shape(outline(i, 160, 94).map((p) => new THREE.Vector2(p.x, -p.y)));
    const mesh = new THREE.Mesh(new THREE.ExtrudeGeometry(shape, { depth: 9, bevelEnabled: true, bevelThickness: 3.5, bevelSize: 2.4, bevelOffset: -2.4, bevelSegments: 5, curveSegments: 1 }), glass);
    mesh.castShadow = true;
    scene.add(mesh);
    return mesh;
  });

  const draw = () => renderer.render(scene, camera);
  const resize = new ResizeObserver(() => {
    const { clientWidth: w, clientHeight: h } = canvas;
    if (!w || !h) return;
    renderer.setSize(w, h, false);
    draw();
  });
  resize.observe(canvas);
  let frame = 0;
  const onPointer = (e: PointerEvent) => {
    const box = canvas.getBoundingClientRect();
    const reach = (v: number) => Math.max(-300, Math.min(300, v * VIEW * 2));
    follow.position.x = reach((e.clientX - box.left) / box.width - 0.5);
    follow.position.y = -reach((e.clientY - box.top) / box.height - 0.5);
    frame ||= requestAnimationFrame(() => { frame = 0; draw(); });
  };
  window.addEventListener('pointermove', onPointer, { passive: true });

  return () => {
    cancelAnimationFrame(frame);
    resize.disconnect();
    window.removeEventListener('pointermove', onPointer);
    blades.forEach((m) => m.geometry.dispose());
    ground.geometry.dispose();
    ground.material.dispose();
    glass.dispose();
    env.dispose();
    pmrem.dispose();
    room.dispose();
    renderer.dispose();
  };
}

/** The Wheel's blades as lit glass, under the SVG that carries the icons and the Selection. Without WebGL the SVG blades show instead. */
export function GlassBlades({ turn }: { turn: number }) {
  const canvas = useRef<HTMLCanvasElement>(null);
  const [ready, setReady] = useState(false);
  useEffect(() => {
    let live = true;
    let dispose: (() => void) | undefined;
    const el = canvas.current!;
    // If the graphics card drops the drawing, the SVG blades take over again.
    const lost = () => setReady(false);
    el.addEventListener('webglcontextlost', lost);
    build(el).then((made) => {
      if (!live) return made();
      dispose = made;
      setReady(true);
    }, () => undefined);
    return () => {
      live = false;
      el.removeEventListener('webglcontextlost', lost);
      dispose?.();
    };
  }, []);
  return <canvas ref={canvas} className={`solid ${ready ? 'is-ready' : ''}`} style={{ rotate: `${turn}deg` }} aria-hidden="true" />;
}
