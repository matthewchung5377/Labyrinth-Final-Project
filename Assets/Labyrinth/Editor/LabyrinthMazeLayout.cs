using UnityEngine;

namespace Labyrinth.Editor
{
    public static partial class LabyrinthSetup
    {
        // Rows A-I, columns 1-9. Every cell is 3 meters; north is +Z.
        static readonly string[] MazeRows = {
            "#########",
            "#...B...#",
            "#.#####.#",
            "#...#LLL#",
            "###.#.###",
            "#...#...#",
            "#.#.#.###",
            "#S#.#..E#",
            "#########"
        };
        static Vector3 Cell(int row, int column, float y = 0) => new Vector3((column - 4) * 3, y, (7 - row) * 3);

        static void BuildMazeLayout(LabyrinthGame game, Transform oldEnvironment, Transform oldObstacles,
            GameObject oldExit, Material walls, Material floor, Material beamMat, Material laserMat, Material exitMat)
        {
            Object.DestroyImmediate(oldEnvironment.gameObject);
            Object.DestroyImmediate(oldObstacles.gameObject);
            Object.DestroyImmediate(oldExit);
            Object.DestroyImmediate(GameObject.Find("StartInstructions"));
            Object.DestroyImmediate(GameObject.Find("LaserInstructions"));
            var environment = new GameObject("MazeEnvironment - 3m cells").transform;
            Box("Floor", environment, new Vector3(0, -0.15f, 9), new Vector3(27, 0.3f, 27), floor);
            Box("Ceiling", environment, new Vector3(0, 3.65f, 9), new Vector3(27, 0.3f, 27), walls);
            for (int r = 0; r < 9; r++)
                for (int c = 0; c < 9; c++)
                    if (MazeRows[r][c] == '#')
                        Box($"Wall_{(char)('A' + r)}{c + 1}", environment, Cell(r, c, 1.75f), new Vector3(3, 3.5f, 3), walls);

            // Small wall sconces light turns and junctions without flattening the dark corridors.
            var torchRoot = new GameObject("Wall Torches").transform;
            torchRoot.SetParent(environment);
            var bracket = Material("Torch Bracket", new Color(0.16f, 0.11f, 0.07f));
            var flame = Material("Torch Flame", new Color(1f, 0.42f, 0.06f), true);
            foreach (var (row, col) in new[] { (6, 1), (5, 1), (5, 3), (3, 3), (1, 1), (1, 7), (2, 7), (3, 7), (3, 5), (5, 5), (7, 5), (5, 7), (7, 7) })
            {
                Vector3 center = Cell(row, col);
                // Only mount on an actual east or west wall. The bracket touches its face.
                bool westWall = MazeRows[row][col - 1] == '#';
                bool eastWall = MazeRows[row][col + 1] == '#';
                if (!westWall && !eastWall) continue;
                Vector3 direction = westWall ? Vector3.left : Vector3.right;
                var root = new GameObject($"Torch_{(char)('A' + row)}{col + 1}").transform;
                root.SetParent(torchRoot);
                root.position = center + direction * 1.415f + Vector3.up * 2.05f;
                Box("Sconce", root, root.position, new Vector3(0.17f, 0.28f, 0.17f), bracket);
                var fire = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                fire.name = "Flame"; fire.transform.SetParent(root, false);
                fire.transform.localPosition = Vector3.up * 0.25f;
                fire.transform.localScale = new Vector3(0.13f, 0.25f, 0.13f);
                Object.DestroyImmediate(fire.GetComponent<Collider>());
                fire.GetComponent<Renderer>().sharedMaterial = flame;
                var light = root.gameObject.AddComponent<Light>();
                light.type = LightType.Point; light.color = new Color(1f, 0.43f, 0.16f);
                light.range = 4.5f; light.intensity = 1.5f; light.shadows = LightShadows.None;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.018f, 0.023f, 0.035f);
            var sun = GameObject.Find("Directional Light");
            if (sun) sun.GetComponent<Light>().intensity = 0f;

            game.spawn.position = Cell(7, 1);
            game.playerRoot.position = game.spawn.position;
            var obstacles = new GameObject("MazeObstacles").transform;
            var beamRoot = new GameObject("DuckingBeam_B4-B6").transform;
            beamRoot.SetParent(obstacles);
            var a = new GameObject("PointA_B4").transform; a.SetParent(beamRoot); a.position = Cell(1, 3, 1.55f);
            var b = new GameObject("PointB_B6").transform; b.SetParent(beamRoot); b.position = Cell(1, 5, 1.55f);
            var obj = Box("MovingBeam - head only", beamRoot, a.position, new Vector3(0.18f, 0.15f, 2.9f), beamMat);
            obj.GetComponent<BoxCollider>().isTrigger = true;
            obj.AddComponent<HazardTrigger>().acceptedParts = PlayerHitbox.BodyPart.Head;
            var rb = obj.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var beam = obj.AddComponent<MovingBeam>(); beam.game = game; beam.pointA = a; beam.pointB = b;
            game.movingBeams = new[] { beam };

            var lasers = new GameObject("LaserMaze_D8-D6 - head hands torso").transform;
            lasers.SetParent(obstacles);
            Laser("Laser01_Vertical_D8", lasers, new Vector3(8.3f, 0.15f, 12.5f), new Vector3(8.3f, 2.6f, 12.5f), laserMat);
            Laser("Laser02_Diagonal_D7", lasers, new Vector3(6, 0.8f, 10.5f), new Vector3(6, 2.1f, 12.3f), laserMat);
            Laser("Laser03_Duck_D6", lasers, new Vector3(3.6f, 1.4f, 10.5f), new Vector3(3.6f, 1.4f, 13.5f), laserMat);
            var exit = Box("Exit_H8", null, Cell(7, 7, 1.5f), new Vector3(0.15f, 3, 2.9f), exitMat);
            exit.GetComponent<BoxCollider>().isTrigger = true; exit.AddComponent<ExitTrigger>();
            // The west face of wall H3 borders the start cell H2.
            var instructions = Label("StartInstructions_OnWall_H3", new Vector3(-7.52f, 1.9f, 1.2f),
                "LABYRINTH\nFind the green exit\nDuck under orange beams\nAvoid the red lasers");
            instructions.characterSize = 0.008f;
            instructions.transform.rotation = Quaternion.Euler(0, 90, 0);
            var laserLabel = Label("LaserInstructions", Cell(3, 6, 2.8f), "LASERS\nWatch your hands and torso");
            laserLabel.transform.rotation = Quaternion.Euler(0, -90, 0);

            var body = game.gameObject.AddComponent<BodyHitboxes>();
            body.game = game; body.head = game.head; body.floorOrigin = game.playerRoot;
            body.leftHand = PreviewHand("PreviewLeftHand", game.head, new Vector3(-0.28f, -0.35f, 0.4f), beamMat);
            body.rightHand = PreviewHand("PreviewRightHand", game.head, new Vector3(0.28f, -0.35f, 0.4f), beamMat);
        }

        static Transform PreviewHand(string name, Transform head, Vector3 position, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Sphere); obj.name = name;
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            obj.transform.SetParent(head, false); obj.transform.localPosition = position;
            obj.transform.localScale = Vector3.one * 0.18f;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj.transform;
        }
    }
}
