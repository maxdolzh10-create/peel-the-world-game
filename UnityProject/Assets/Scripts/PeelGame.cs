using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public partial class PeelGame : MonoBehaviour
{
    public Shader surfaceShader, standardShader, skyShader, oceanShader;
    const int N = 144, Total = N * N, Chunk = 12;
    const float Half = N / 2f;
    [Serializable] public class SaveData
    {
        public string cells;
        public int cutter, drill, courier;
        public int coins = 20, bag, tool, capacity, motors, artifact, sold;
        public int speed, reach, value, sprint, motorPower, motorSpeed, motorRange, motorSlots;
        public float[] motorPositions;
        public Vector3 position;
        public float yaw, pitch;
        public bool hasPosition;
    }
    SaveData data = new SaveData();
    bool[] peeled = new bool[Total];
    int cleared;
    readonly MeshFilter[,] films = new MeshFilter[N / Chunk, N / Chunk];
    readonly HashSet<Vector2Int> dirty = new HashSet<Vector2Int>();
    readonly List<Vector2Int> motorCells = new List<Vector2Int>();
    CharacterController controller;
    Camera eyes;
    Transform player, hand;
    float yaw, pitch, fall, peelTimer, motorTimer, saveTimer, noticeTimer;
    string notice = "";
    bool shop, confirmReset, completed, initialized;
    Material surface, filmMat, groundMat, plain, waterMat;
    readonly Dictionary<Color32, Material> mats = new Dictionary<Color32, Material>();
    Transform station, artifact;
    bool hasTarget;
    AudioSource audioSource;
    AudioClip peelSound, coinSound;
    Vector2Int target;
    Vector3 hitPoint;
    string SavePath => Path.Combine(Application.persistentDataPath, biome==0 ? "island.json" : "island"+biome+".json");
    int BagLimit => 16 + data.capacity * 24;
    int Width => 1 + data.tool / 2;
    int Depth => 1 + data.tool;
    int Price => 2 + biome + data.tool + data.value * 2 + Mathf.Min(6,data.sold/250);
    float DistToStation => Vector3.Distance(new Vector3(player.position.x, 0, player.position.z), station.position);
    public float Progress => (float)cleared / Total;

    void Start()
    {
        PrepareBiome();
        Load();
        if (data.cells == null)
            for (int z=N/2-20;z<=N/2-17;z++) for (int x=N/2-2;x<=N/2+1;x++)
                if (!peeled[Index(x,z)]) { peeled[Index(x,z)]=true; cleared++; }
        CreateWorld();
        CreatePlayer();
        CreateAudio();
        initialized = true;
        LaunchMenu();
        Say("Удерживай ЛКМ на плёнке. F у станции — сдать материал.");
    }
    void Load()
    {
        ReadSlot(SavePath);
        if(data.cells==null) ReadSlot(SavePath+".bak");
    }
    void ReadSlot(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                var s = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (s != null && s.cells != null && s.cells.Length == 48*48)
                {
                    char[] migrated = new string('0',Total).ToCharArray();
                    int offset=(N-48)/2;
                    for(int z=0;z<48;z++) for(int x=0;x<48;x++)
                        migrated[(z+offset)*N+x+offset]=s.cells[z*48+x];
                    s.cells=new string(migrated);
                    if(s.motorPositions!=null)
                        for(int i=0;i<s.motorPositions.Length;i++) s.motorPositions[i]+=offset;
                }
                if (s != null && s.cells != null && s.cells.Length == Total)
                {
                    data = s;
                    for (int i = 0; i < Total; i++) if (s.cells[i] == '1') { peeled[i] = true; cleared++; }
                    if (s.motorPositions != null)
                        for (int i = 0; i + 1 < s.motorPositions.Length; i += 2)
                        {
                            int x = (int)s.motorPositions[i], z = (int)s.motorPositions[i + 1];
                            if (Inside(x, z)) motorCells.Add(new Vector2Int(x, z));
                        }
                }
            }
        }
        catch (Exception e) { Debug.LogWarning("Save could not be loaded: " + e.Message); }
    }
    bool Save()
    {
        if (!initialized) return false;
        try
        {
            char[] chars = new char[Total];
            for (int i = 0; i < Total; i++) chars[i] = peeled[i] ? '1' : '0';
            data.cells = new string(chars);
            data.motorPositions = new float[motorCells.Count * 2];
            for (int i = 0; i < motorCells.Count; i++)
            { data.motorPositions[i * 2] = motorCells[i].x; data.motorPositions[i * 2 + 1] = motorCells[i].y; }
            data.position = player.position; data.yaw = yaw; data.pitch = pitch; data.hasPosition = true;
            string temp=SavePath+".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data));
            if(File.Exists(SavePath)) File.Replace(temp, SavePath, SavePath+".bak");
            else File.Move(temp,SavePath);
            return true;
        }
        catch (Exception e) { Debug.LogWarning("Save failed: " + e.Message); Say("Ошибка сохранения"); return false; }
    }
    void OnApplicationQuit() => Save();
    void OnApplicationPause(bool paused) { if (paused) Save(); }
    static bool Inside(int x, int z) => x >= 0 && z >= 0 && x < N && z < N;
    static int Index(int x, int z) => z * N + x;
    static Vector3 Cell(int x, int z, float y = 0) => new Vector3(x - Half + .5f, y, z - Half + .5f);
    void Say(string s) { notice = s; noticeTimer = 4; }
    void LockCursor(bool locked)
    { Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !locked; }
    void Update()
    {
        if (!initialized) return;
        if(Input.GetKeyDown(KeyCode.Escape)) {
            if(shop) { shop=false; LockCursor(true); }
            else if(panel!=0) panel=0;
            else { menu=!menu; LockCursor(!menu); if(menu) Save(); }
            return;
        }
        if(menu) return;
        float dt = Time.deltaTime;
        UpdateReels(dt);
        Atmosphere(dt);
        noticeTimer -= dt; peelTimer -= dt; motorTimer -= dt; saveTimer += dt;
        if (Input.GetKeyDown(KeyCode.Tab))
        { shop = !shop; confirmReset = false; LockCursor(!shop); }
        if (!shop)
        {
            yaw += Input.GetAxisRaw("Mouse X") * sensitivity;
            pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * sensitivity, -82, 82);
            player.rotation = Quaternion.Euler(0, yaw, 0);
            eyes.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            Vector3 move = player.right * Input.GetAxisRaw("Horizontal") + player.forward * Input.GetAxisRaw("Vertical");
            if (move.sqrMagnitude > 1) move.Normalize();
            if (controller.isGrounded && fall < 0) fall = -2;
            if (controller.isGrounded && Input.GetKeyDown(KeyCode.Space)) fall = 5.2f;
            fall -= 15 * dt;
            controller.Move((move * (Input.GetKey(KeyCode.LeftShift) ? 6 + data.sprint*.65f : 3.8f) + Vector3.up * fall) * dt);
            if (player.position.y < -10) { controller.enabled = false; player.position = new Vector3(0, 1, -21); controller.enabled = true; fall = 0; }
            UpdateTarget();
            if(Input.GetMouseButtonDown(1) && hasTarget && data.drill>0 && peelTimer<=0 && data.bag<BagLimit) {
                int r=data.drill+1;
                int n=PeelArea(target-new Vector2Int(r,0),Vector2Int.right,2*r+1,2*r+1,BagLimit-data.bag);
                data.bag+=n; peelTimer=1.5f; PlaySound(pulse); AnimatePeel(hitPoint,Direction());
            }
            if (Input.GetMouseButton(0) && hasTarget && peelTimer <= 0)
            {
                if (data.bag >= BagLimit) { Say("Рюкзак полон. Сдай плёнку у станции."); peelTimer = 1; }
                else
                {
                    Vector2Int dir = Direction();
                    int count = PeelArea(target, dir, Width+data.cutter*2, Depth, BagLimit - data.bag);
                    data.bag += count;
                    peelTimer = Mathf.Max(.075f, .32f - data.tool * .015f - data.speed * .025f);
                    if (count > 0) { AnimatePeel(hitPoint, dir); PlaySound(peelSound); }
                }
            }
            if (Input.GetKeyDown(KeyCode.F))
            {
                if (DistToStation < 6) Sell();
                else if (artifact != null && data.artifact == 0 && Vector3.Distance(player.position, artifact.position) < 3 && ArtifactVisible()) CollectArtifact();
                else Say("Подойди к станции или найденному артефакту.");
            }
            if (Input.GetKeyDown(KeyCode.Q)) PlaceMotor();
        }
        else hasTarget = false;
        if(data.courier>0 && data.bag>=BagLimit) Sell();
        if (motorTimer <= 0)
        {
            motorTimer = Mathf.Max(.25f, 1.2f-data.motorSpeed*.14f);
            foreach (var m in motorCells)
            {
                int radius=6+data.motorRange*5, best=int.MaxValue;
                Vector2Int nearest=new Vector2Int(-1,-1);
                for(int z=Mathf.Max(0,m.y-radius);z<=Mathf.Min(N-1,m.y+radius);z++)
                    for(int x=Mathf.Max(0,m.x-radius);x<=Mathf.Min(N-1,m.x+radius);x++)
                    {
                        int dx=x-m.x, dz=z-m.y, d=dx*dx+dz*dz;
                        if(d<=radius*radius && d<best && !peeled[Index(x,z)])
                        { best=d; nearest=new Vector2Int(x,z); }
                    }
                if(nearest.x>=0)
                    data.coins+=PeelArea(nearest,new Vector2Int(1,0),2+data.motorPower/2,2+data.motorPower,4+data.motorPower*3)*Price;
            }
        }
        if (dirty.Count > 0)
        {
            foreach (var c in dirty) RebuildFilm(c.x, c.y);
            dirty.Clear();
        }
        UpdateArtifact();
        if (saveTimer >= 15) { saveTimer = 0; Save(); }
    }
    void UpdateTarget()
    {
        hasTarget = false;
        Ray ray = new Ray(eyes.transform.position, eyes.transform.forward);
        var plane = new Plane(Vector3.up, Vector3.up * .06f);
        if (!plane.Raycast(ray, out float d) || d > 6+data.reach*1.5f) return;
        Vector3 p = ray.GetPoint(d);
        int x = Mathf.FloorToInt(p.x + Half), z = Mathf.FloorToInt(p.z + Half);
        if (!Inside(x,z) || peeled[Index(x,z)]) return;
        if (Physics.Raycast(ray, out RaycastHit hit, d - .1f) && hit.collider != controller) return;
        target = new Vector2Int(x,z); hitPoint = p; hasTarget = true;
    }
    Vector2Int Direction()
    {
        Vector3 f = eyes.transform.forward;
        return Mathf.Abs(f.x) > Mathf.Abs(f.z) ? new Vector2Int(f.x >= 0 ? 1 : -1, 0) : new Vector2Int(0, f.z >= 0 ? 1 : -1);
    }
    int PeelArea(Vector2Int start, Vector2Int dir, int width, int depth, int limit)
    {
        int n = 0;
        Vector2Int side = new Vector2Int(-dir.y, dir.x);
        for (int d = 0; d < depth && n < limit; d++)
            for (int w = 0; w < width && n < limit; w++)
            {
                Vector2Int p = start + dir*d + side*(w - (width-1)/2);
                if (!Inside(p.x,p.y) || peeled[Index(p.x,p.y)]) continue;
                peeled[Index(p.x,p.y)] = true; cleared++; n++;
                dirty.Add(new Vector2Int(p.x / Chunk, p.y / Chunk));
            }
        if (n > 0 && cleared == Total) Say("Остров полностью освобождён!");
        return n;
    }
    void Sell()
    {
        if (data.bag == 0) { Say("Рюкзак пуст."); return; }
        int earned = data.bag * Price + ((data.sold+data.bag)/100-data.sold/100)*150;
        data.coins += earned; data.sold += data.bag; data.bag = 0;
        PlaySound(coinSound);
        Say("Материал сдан. +" + earned + " жетонов."); Save();
    }
    void PlaceMotor()
    {
        if (data.coins < 120) { Say("Катушка стоит 120 жетонов."); return; }
        if (!hasTarget) { Say("Наведи взгляд на плёнку для установки катушки."); return; }
        if (motorCells.Count >= 12+data.motorSlots*4) { Say("Расширь лимит катушек в мастерской."); return; }
        data.coins -= 120; data.motors++;
        motorCells.Add(target); CreateMotor(target); Say("Катушка установлена. Материал продаётся автоматически."); Save();
        PlaySound(coinSound);
    }
    bool ArtifactVisible() => peeled[Index(N/2, N/2+6)] || Progress >= .65f;
    void CollectArtifact()
    {
        PlaySound(pulse); data.coins+=500; data.artifact = 1; Say("Найден журнал острова! Осталось завершить очистку."); Save();
    }
    void CreateAudio()
    {
        audioSource=gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake=false; audioSource.volume=.42f;
        peelSound=MakeSound(false); coinSound=MakeSound(true);
    }
    AudioClip MakeSound(bool coin)
    {
        const int rate=22050;
        int length=coin ? 4400 : 3300;
        float[] samples=new float[length];
        var rng=new System.Random(coin ? 40 : 19);
        for(int i=0;i<length;i++)
        {
            float t=(float)i/rate, u=(float)i/length;
            float env=Mathf.Sin(Mathf.PI*u);
            samples[i]=coin
                ? .32f*env*(Mathf.Sin(2*Mathf.PI*880*t)+.4f*Mathf.Sin(2*Mathf.PI*1320*t))
                : .21f*env*((float)(rng.NextDouble()*2-1)*.65f + .35f*Mathf.Sin(2*Mathf.PI*(460*t+900*t*t)));
        }
        var clip=AudioClip.Create(coin?"Token":"Film peel",length,1,rate,false);
        clip.SetData(samples,0); return clip;
    }
    void PlaySound(AudioClip clip) { if(audioSource && clip) audioSource.PlayOneShot(clip); }
}
