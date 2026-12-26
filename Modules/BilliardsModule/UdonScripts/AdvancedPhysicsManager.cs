using System;
using Basis.Shims;
using UnityEngine;

[Cilboxable]
public class AdvancedPhysicsManager : MonoBehaviour
{
    public string PHYSICSNAME = "<color=#FFD700>Advanced V0.6Y</color>";
    [SerializeField] AudioClip[] hitSounds;
    [SerializeField] AudioClip[] bounceSounds;
    [SerializeField] AudioClip[] cushionSounds;
    [Tooltip("Clamp the cue-ball collision point to center + Radius*this (Limits max applicable spin, as miss-cue isn't possible)")]
    public float CueMaxHitRadius = 0.6f;
    public bool isHandleCollison5_2 = false;
    [Tooltip("Friction between balls, altering it will adjust how much throw balls receive in collisions. (Ball dirtiness)\nRecommended range 0.5 - 1.5")]
    public float muFactor_for_5_2 = 0.7f;

    [NonSerialized] public float inV0;
    [NonSerialized] public BilliardsModule table_;

    private const float k_FIXED_TIME_STEP = 1 / 80f;
    private const float k_GRAVITY = 9.80665f;
    private const float k_MAX_DELTA = 0.1f;
    private const float k_MAX_DELTA_MOBILE = 0.05f;
    private float maxDelta = k_MAX_DELTA;
    private const float k_EQUAL_SQ = 1E-05f * 1E-05f;

    private Color markerColorYes = new Color(0.0f, 1.0f, 0.0f, 1.0f);
    private Color markerColorNo = new Color(1.0f, 0.0f, 0.0f, 1.0f);
    private Material markerMaterial;

    private BilliardsModule table;
    private Transform table_Surface;
    private Transform space;
    private GameObject[] balls;
    private Transform[] ballTransforms;
    private AudioSource[] ballAudio;
    private int ballCount;

    private float[] px, py, pz, vx, vy, vz, wx, wy, wz;
    private float[] rotX, rotY, rotZ;
    private int[] inBounds, inPocketBounds, transitioning, moved;
    private float[] vertX = new float[5], vertY = new float[5], vertZ = new float[5];

    private float accumulatedTime;
    private float pocketedTime;
    private bool jumpShotFlewOver, cueBallHasCollided;
    private float railX, railY, railZ;
    private float dX, dY, dZ;
    private float tvx, tvy, tvz, twx, twy, twz;

    private float k_BALL_DSQRPE = 0.003598f;
    private float k_BALL_DIAMETRESQ = 0.0036f;
    private float k_BALL_DIAMETRE = 0.06f;
    private float k_BALL_RADIUS = 0.03f;
    private float k_BALL_RADIUS_SQRPE;
    private float k_BALL_DSQR = 0.0036f;
    private float k_BALL_MASS = 0.16f;
    private float k_BALL_RSQR = 0.0009f;
    private float k_BALL_E = 0.98f;
    private float muFactor = 1f;
    private float k_F_SLIDE = 0.2f, k_F_ROLL = 0.008f, k_F_SPIN = 0.022f, k_F_SPIN_RATE = 5.0122876f, K_BOUNCE_FACTOR = 0.5f;
    private bool isDRate = true, isMatModel = true, isDynamicRestitution, isCushionFrictionConstant, useRailLower;
    private float k_E_C = 0.85f, k_Cushion_MU = 0.2f;
    private const float K_F_CUSHION = 0.2f;
    private const float k_CUSHION_DELTA_P = 0.01f;
    private const int k_CUSHION_MAX_STEPS = 1000;
    private const int kMinCollisionSteps = 32;
    private float sideSpinPatchInUse;
    private float cmM, cmR, cmSin, cmCos, cmMUw, cmMUs;
    private float cmVx, cmVz, cmWx, cmWy, cmWz;
    private float cnVx, cnVz, cnWx, cnWy, cnWz;
    private float k_INNER_RADIUS_CORNER, k_INNER_RADIUS_CORNER2, k_INNER_RADIUS_CORNER_SQ, k_INNER_RADIUS_CORNER_SQ2;
    private float k_INNER_RADIUS_SIDE, k_INNER_RADIUS_SIDE2, k_INNER_RADIUS_SIDE_SQ, k_INNER_RADIUS_SIDE_SQ2;
    private float k_FACING_ANGLE_CORNER, k_FACING_ANGLE_SIDE;
    private float k_TABLE_WIDTH, k_TABLE_HEIGHT, k_POCKET_WIDTH_CORNER, k_POCKET_HEIGHT_CORNER, k_POCKET_RADIUS_SIDE, k_POCKET_DEPTH_SIDE, k_CUSHION_RADIUS;
    private float k_RAIL_HEIGHT_UPPER, k_RAIL_HEIGHT_LOWER_CACHED, k_RAIL_HEIGHT_LOWER, k_RAIL_DEPTH_WIDTH, k_RAIL_DEPTH_HEIGHT, k_POCKET_RESTITUTION;
    private bool furthest_vE, furthest_vF, closest_vE, closest_vF;
    private float r_k_CUSHION_RADIUS, vertRadiusSQRPE, vertRadius, k_MINOR_REGION_CONST;
    private float tableEdgeX, tableEdgeY, tableBoundsX, tableBoundsY, caromEdgeX, caromEdgeZ;

    private float vEx, vEy, vEz, vE2x, vE2y, vE2z, vFx, vFy, vFz, vF2x, vF2y, vF2z;
    private float vAx, vAy, vAz, vBx, vBy, vBz, vCx, vCy, vCz, vDx, vDy, vDz;
    private float pKx, pKy, pKz, pLx, pLy, pLz, pNx, pNy, pNz, pPx, pPy, pPz, pQx, pQy, pQz, pRx, pRy, pRz;
    private float ADx, ADy, ADz, ADNx, ADNy, ADNz, BYx, BYy, BYz, BYNx, BYNy, BYNz, CZx, CZy, CZz, CZNx, CZNy, CZNz;

    private float cueLlposX, cueLlposY, cueLlposZ, cueDirX, cueDirY, cueDirZ, cueHitX, cueHitY, cueHitZ, cue_fdir;
    private float cueJX, cueJY, cueJZ, cueQX, cueQY, cueQZ, cueA, cueB, cueC, cueTheta, cueCos, cueSin;
    private float qrx, qry, qrz;
    private float rqx, rqy, rqz, rqw;
    private float[] ray = new float[BasisSphereCastShim.RayLength];
    private float tenToMinus3;

    public void _Init()
    {
        table = table_;
        table_Surface = table.tableSurface;
        space = transform;

        _InitConstants();

        balls = table.balls;
        ballCount = balls.Length;
        px = new float[ballCount]; py = new float[ballCount]; pz = new float[ballCount];
        vx = new float[ballCount]; vy = new float[ballCount]; vz = new float[ballCount];
        wx = new float[ballCount]; wy = new float[ballCount]; wz = new float[ballCount];
        rotX = new float[ballCount]; rotY = new float[ballCount]; rotZ = new float[ballCount];
        inBounds = new int[ballCount];
        inPocketBounds = new int[ballCount];
        transitioning = new int[ballCount];
        moved = new int[ballCount];
        ballTransforms = new Transform[ballCount];
        ballAudio = new AudioSource[ballCount];
        for (int i = 0; i < ballCount; i++)
        {
            inBounds[i] = 1;
            ballTransforms[i] = balls[i].transform;
            ballAudio[i] = balls[i].GetComponent<AudioSource>();
        }
    }

    public void _FixedTick()
    {
        if (table.gameLive)
        {
            tickCue();
        }

        if (!table.isLocalSimulationRunning) return;

        float newAccumulatedTime = (float)(accumulatedTime + Time.fixedDeltaTime);
        if (newAccumulatedTime < 0f) newAccumulatedTime = 0f;
        else if (newAccumulatedTime > maxDelta) newAccumulatedTime = maxDelta;
        if (newAccumulatedTime >= k_FIXED_TIME_STEP)
        {
            loadAll();
            while (newAccumulatedTime >= k_FIXED_TIME_STEP)
            {
                table._BeginPerf(table.PERF_PHYSICS_MAIN);
                tickOnce();
                table._EndPerf(table.PERF_PHYSICS_MAIN);
                newAccumulatedTime = (float)(newAccumulatedTime - k_FIXED_TIME_STEP);
            }
            storeAll();
            BasisTransformBatchShim.RotateWorld(ballTransforms, space, rotX, rotY, rotZ);
            for (int i = 0; i < ballCount; i++)
            {
                rotX[i] = 0f;
                rotY[i] = 0f;
                rotZ[i] = 0f;
            }
        }

        accumulatedTime = newAccumulatedTime;
    }

    private void loadAll()
    {
        BasisVectorArrayShim.Split(table.ballsP, px, py, pz);
        BasisVectorArrayShim.Split(table.ballsV, vx, vy, vz);
        BasisVectorArrayShim.Split(table.ballsW, wx, wy, wz);
    }

    private void storeAll()
    {
        BasisVectorArrayShim.Join(px, py, pz, table.ballsP);
        BasisVectorArrayShim.Join(vx, vy, vz, table.ballsV);
        BasisVectorArrayShim.Join(wx, wy, wz, table.ballsW);
    }

    private void triggerPocketBall(int id, bool outOfBounds)
    {
        storeAll();
        table._TriggerPocketBall(id, outOfBounds);
        loadAll();
    }

    private void triggerSimulationEnded()
    {
        storeAll();
        table._TriggerSimulationEnded(false);
        loadAll();
    }

    private void play(int id, AudioClip clip, float volume)
    {
        if (clip == null) return;
        AudioSource source = ballAudio[id];
        if (source != null) source.PlayOneShot(clip, volume);
    }

    private void tickOnce()
    {
        bool ballsMoving = false;

        uint sn_pocketed = table.ballsPocketedLocal;

        table._BeginPerf(table.PERF_PHYSICS_BALL);
        for (int i = 0; i < ballCount; i++) moved[i] = 0;

        uint ball_bit = 0x1u;
        bool is4Ball = table.is4Ball;
        for (int i = 0; i < ballCount; i++)
        {
            float moveTimeLeft = k_FIXED_TIME_STEP;
            int collidedBall = -1;
            int predictedHitBall = -1;
            int checkBall = -1;
            int numSteps = 0;
            while (moveTimeLeft > 0f)
            {
                numSteps++;
                if ((ball_bit & sn_pocketed) == 0U)
                {
                    float deltaTime = moveTimeLeft;
                    float startX = px[i], startY = py[i], startZ = pz[i];

                    float mx = (float)(vx[i] * deltaTime), my = (float)(vy[i] * deltaTime), mz = (float)(vz[i] * deltaTime);
                    float msq = (float)((float)((float)(mx * mx) + (float)(my * my)) + (float)(mz * mz));
                    if (msq != 0)
                    {
                        calculateDeltaPosition(sn_pocketed, i, deltaTime, ref predictedHitBall, collidedBall > -2, inPocketBounds[i] != 0);
                        px[i] = px[i] + dX;
                        py[i] = py[i] + dY;
                        pz[i] = pz[i] + dZ;
                    }

                    bool doColCheck = false;
                    if (predictedHitBall > -1 && predictedHitBall != collidedBall)
                    {
                        checkBall = predictedHitBall;
                        doColCheck = true;
                    }
                    collidedBall = predictedHitBall;

                    float cvx = vx[i], cvy = vy[i], cvz = vz[i];
                    float cwx = wx[i], cwy = wy[i], cwz = wz[i];
                    if (!((float)((float)((float)(cvx * cvx) + (float)(cvy * cvy)) + (float)(cvz * cvz)) < k_EQUAL_SQ) || !((float)((float)((float)(cwx * cwx) + (float)(cwy * cwy)) + (float)(cwz * cwz)) < k_EQUAL_SQ))
                    {
                        bool hitCushion;
                        if (is4Ball)
                        {
                            hitCushion = _phy_ball_table_carom(i);
                        }
                        else
                        {
                            hitCushion = _phy_ball_table_std(i);
                        }

                        if (predictedHitBall != -1 || hitCushion)
                        {
                            float ax = (float)(px[i] - startX), ay = (float)(py[i] - startY), az = (float)(pz[i] - startZ);
                            float actualMoveDistance = Mathf.Sqrt((float)((float)(ax * ax) + (float)(ay * ay)) + (float)(az * az));
                            if (msq == 0)
                                moveTimeLeft = 0;
                            else
                                moveTimeLeft = (float)(moveTimeLeft * (float)(1 - (float)(actualMoveDistance / Mathf.Sqrt(msq))));
                        }
                        else moveTimeLeft = 0;

                        if (_phy_ball_pockets(i, is4Ball))
                        {
                            moveTimeLeft = 0;
                            moved[i] = 0;
                        }
                        else
                        {
                            moved[i] = updateVelocity(i, deltaTime - moveTimeLeft, hitCushion, inPocketBounds[i] != 0) ? 1 : 0;

                            if (doColCheck) { stepOneBall(i, sn_pocketed, checkBall); }

                            if (inBounds[i] == 0 && moved[i] == 0 && !table.isPracticeMode)
                            {
                                table._TriggerBallFallOffFoul();
                                triggerPocketBall(i, true);
                            }
                        }
                    }
                    else
                    {
                        moveTimeLeft = 0;
                        moved[i] = 0;
                    }

                    if (moved[i] != 0) ballsMoving = true;
                }
                else
                {
                    moveTimeLeft = 0;
                }
                if (numSteps > 2) break;
            }
            ball_bit <<= 1;
        }
        table._EndPerf(table.PERF_PHYSICS_BALL);

        if (!ballsMoving)
        {
            if ((float)(Time.time - pocketedTime) > 1f)
            {
                triggerSimulationEnded();
                return;
            }
        }

        if (is4Ball) return;

        if (table.isSnooker6Red)
        {
            if (!cueBallHasCollided && py[0] > 0)
            {
                ball_bit = 0x1U;
                float cueX = px[0], cueZ = pz[0];
                bool flewOverThisFrame = false;
                for (int i = 1; i < ballCount; i++)
                {
                    ball_bit <<= 1;
                    if ((ball_bit & sn_pocketed) > 0U) continue;
                    float ddx = (float)(cueX - px[i]);
                    float ddz = (float)(cueZ - pz[i]);
                    if (Mathf.Sqrt((float)(ddx * ddx) + (float)(ddz * ddz)) < k_BALL_DIAMETRE)
                    {
                        jumpShotFlewOver = true;
                        flewOverThisFrame = true;
                    }
                }
                if (jumpShotFlewOver && !flewOverThisFrame)
                {
                    table._TriggerJumpShotFoul();
                    jumpShotFlewOver = false;
                }
            }
        }
    }

    private void calculateDeltaPosition(uint sn_pocketed, int id, float timeStep, ref int predictedHitBall, bool doTable, bool inPocket)
    {
        float posX = px[id], posY = py[id], posZ = pz[id];
        float odX = (float)(vx[id] * timeStep), odY = (float)(vy[id] * timeStep), odZ = (float)(vz[id] * timeStep);
        float odSq = (float)((float)((float)(odX * odX) + (float)(odY * odY)) + (float)(odZ * odZ));
        if (odSq < k_EQUAL_SQ)
        {
            dX = odX; dY = odY; dZ = odZ;
            return;
        }
        float reachSq = (float)(odSq * 1.002f);
        float[] r = ray;
        r[BasisSphereCastShim.RayOriginX] = posX;
        r[BasisSphereCastShim.RayOriginY] = posY;
        r[BasisSphereCastShim.RayOriginZ] = posZ;
        r[BasisSphereCastShim.RayDirectionX] = vx[id];
        r[BasisSphereCastShim.RayDirectionY] = vy[id];
        r[BasisSphereCastShim.RayDirectionZ] = vz[id];
        r[BasisSphereCastShim.RayDistance] = float.MaxValue;

        uint skip = sn_pocketed | (1u << id);
        if (predictedHitBall >= 0) skip |= 1u << predictedHitBall;
        bool overlapping;
        int ballHit = BasisSphereCastShim.NormalizeAndSweepSpheres(r, px, py, pz, ballCount, skip, k_BALL_DSQRPE, k_BALL_DIAMETRESQ, out overlapping);
        float nX = r[BasisSphereCastShim.RayDirectionX], nY = r[BasisSphereCastShim.RayDirectionY], nZ = r[BasisSphereCastShim.RayDirectionZ];
        float minnmag = r[BasisSphereCastShim.RayDistance];
        int hitid = -1;
        if (overlapping)
        {
            predictedHitBall = ballHit;
            dX = 0f; dY = 0f; dZ = 0f;
            return;
        }
        if (ballHit >= 0) hitid = ballHit;

        bool hitTable = false;
        if (doTable)
        {
            float sx = posX >= 0F ? 1F : -1F;
            float sz = posZ >= 0F ? 1F : -1F;
            float nvX = (float)(nX * sx), nvY = (float)(nY * 1f), nvZ = (float)(nZ * sz);
            if (inPocket)
            {
                float aX = (float)(posX * sx), aY = (float)(posY * 1f), aZ = (float)(posZ * sz);

                float e1x = (float)(aX - vEx), e1y = (float)(aY - vEy), e1z = (float)(aZ - vEz);
                float f1x = (float)(aX - vFx), f1y = (float)(aY - vFy), f1z = (float)(aZ - vFz);
                float ppX, ppY, ppZ, pocketRad;
                if ((float)((float)((float)(e1x * e1x) + (float)(e1y * e1y)) + (float)(e1z * e1z)) < (float)((float)((float)(f1x * f1x) + (float)(f1y * f1y)) + (float)(f1z * f1z)))
                {
                    if (closest_vE)
                    {
                        ppX = vE2x; ppY = vE2y; ppZ = vE2z;
                        pocketRad = k_INNER_RADIUS_CORNER2;
                    }
                    else
                    {
                        ppX = vEx; ppY = vEy; ppZ = vEz;
                        pocketRad = k_INNER_RADIUS_CORNER;
                    }
                }
                else
                {
                    if (closest_vF)
                    {
                        ppX = vF2x; ppY = vF2y; ppZ = vF2z;
                        pocketRad = k_INNER_RADIUS_SIDE2;
                    }
                    else
                    {
                        ppX = vFx; ppY = vFy; ppZ = vFz;
                        pocketRad = k_INNER_RADIUS_SIDE;
                    }
                }

                float edX = (float)(aX - ppX), edY = 0f, edZ = (float)(aZ - ppZ);
                float edMag = Mathf.Sqrt((float)((float)(edX * edX) + (float)(edY * edY)) + (float)(edZ * edZ));
                if (edMag > 1E-05f)
                {
                    edX = (float)(edX / edMag); edY = (float)(edY / edMag); edZ = (float)(edZ / edMag);
                }
                else
                {
                    edX = 0f; edY = 0f; edZ = 0f;
                }
                float peX = (float)(ppX + (float)(edX * pocketRad)), peZ = (float)(ppZ + (float)(edZ * pocketRad));
                float peY = -k_BALL_RADIUS;
                if ((float)((float)((float)(aX * edX) + (float)(aY * edY)) + (float)(aZ * edZ)) < 0)
                {
                    if (BasisSphereCastShim.RaySphere(aX, aY, aZ, nvX, nvY, nvZ, peX, peY, peZ, k_BALL_RADIUS_SQRPE, ref minnmag))
                    {
                        hitTable = true;
                        hitid = -100;
                    }
                }
            }
            else
            {
                if (odY < 0 && inBounds[id] != 0)
                {
                    float s = -((float)(k_BALL_RADIUS + 0.001f));
                    if (BasisSphereCastShim.SpherePlane(posX, posY, posZ, nX, nY, nZ, 0f * s, 1f * s, 0f * s, 0f, 1f, 0f, k_BALL_RADIUS, ref minnmag))
                    {
                        hitTable = true;
                        hitid = -1;
                    }
                }
                if (odX > 0)
                {
                    float gap = (float)((float)((float)((float)(pRx + 0.001f) - k_BALL_RADIUS) - posX) - 1E-06f);
                    if ((float)(posX + k_BALL_RADIUS) <= pRx && !(gap > 0f && (float)(gap * gap) > reachSq))
                    {
                        if (BasisSphereCastShim.SpherePlane(posX, posY, posZ, nX, nY, nZ, pRx + 0.001f, pRy, pRz, -1f, -0f, -0f, k_BALL_RADIUS, ref minnmag))
                        {
                            hitTable = true;
                            hitid = -1;
                        }
                    }
                }
                else
                {
                    float gap = (float)((float)((float)(posX + (float)(pRx + 0.001f)) - k_BALL_RADIUS) - 1E-06f);
                    if ((float)(posX - k_BALL_RADIUS) >= -pRx && !(gap > 0f && (float)(gap * gap) > reachSq))
                    {
                        if (BasisSphereCastShim.SpherePlane(posX, posY, posZ, nX, nY, nZ, -pRx - 0.001f, -pRy, -pRz, 1f, 0f, 0f, k_BALL_RADIUS, ref minnmag))
                        {
                            hitTable = true;
                            hitid = -1;
                        }
                    }
                }
                if (odZ > 0)
                {
                    float gap = (float)((float)((float)((float)(pNz + 0.001f) - k_BALL_RADIUS) - posZ) - 1E-06f);
                    if ((float)(posZ + k_BALL_RADIUS) <= pNz && !(gap > 0f && (float)(gap * gap) > reachSq))
                    {
                        if (BasisSphereCastShim.SpherePlane(posX, posY, posZ, nX, nY, nZ, pNx, pNy, pNz + 0.001f, -0f, -0f, -1f, k_BALL_RADIUS, ref minnmag))
                        {
                            hitTable = true;
                            hitid = -1;
                        }
                    }
                }
                else
                {
                    float gap = (float)((float)((float)(posZ + (float)(pNz + 0.001f)) - k_BALL_RADIUS) - 1E-06f);
                    if ((float)(posZ - k_BALL_RADIUS) >= -pNz && !(gap > 0f && (float)(gap * gap) > reachSq))
                    {
                        if (BasisSphereCastShim.SpherePlane(posX, posY, posZ, nX, nY, nZ, -pNx, -pNy, -pNz - 0.001f, 0f, 0f, 1f, k_BALL_RADIUS, ref minnmag))
                        {
                            hitTable = true;
                            hitid = -1;
                        }
                    }
                }
            }
            if (posY < k_RAIL_HEIGHT_UPPER && vertexInReach(posX * sx, posZ * sz, odX, odY, odZ))
            {
                int vertex = BasisSphereCastShim.RaySpheres(posX * sx, 0f * 1f, posZ * sz, nvX, nvY, nvZ, vertX, vertY, vertZ, 5, vertRadiusSQRPE, ref minnmag);
                if (vertex >= 0)
                {
                    hitTable = true;
                    hitid = -2 - vertex;
                }
            }
        }

        if (hitid > -1 || hitTable)
        {
            if ((float)(minnmag * minnmag) < (float)((float)((float)(odX * odX) + (float)(odY * odY)) + (float)(odZ * odZ)))
            {
                predictedHitBall = hitid;
                dX = nX * minnmag; dY = nY * minnmag; dZ = nZ * minnmag;
                return;
            }
        }

        dX = odX; dY = odY; dZ = odZ;
    }

    private bool vertexInReach(float ox, float oz, float odX, float odY, float odZ)
    {
        float travel = (float)((float)((odX < 0f ? -odX : odX) + (odY < 0f ? -odY : odY)) + (odZ < 0f ? -odZ : odZ));
        float reach = (float)((float)(vertRadius + (float)(travel * 1.002f)) + 1E-06f);
        float reachSq = (float)(reach * reach);
        for (int k = 0; k < 5; k++)
        {
            float ex = (float)(ox - vertX[k]), ey = vertY[k], ez = (float)(oz - vertZ[k]);
            if ((float)((float)((float)(ex * ex) + (float)(ey * ey)) + (float)(ez * ez)) <= reachSq)
            {
                return true;
            }
        }
        return false;
    }

    private void stepOneBall(int id, uint sn_pocketed, int checkBall)
    {
        uint ball_bit = 1u << checkBall;
        if ((ball_bit & sn_pocketed) != 0U) return;

        float deltaX = (float)(px[checkBall] - px[id]), deltaY = (float)(py[checkBall] - py[id]), deltaZ = (float)(pz[checkBall] - pz[id]);
        float dist = (float)((float)((float)(deltaX * deltaX) + (float)(deltaY * deltaY)) + (float)(deltaZ * deltaZ));
        if (dist < k_BALL_DIAMETRESQ)
        {
            dist = Mathf.Sqrt(dist);
            float nX = (float)(deltaX / dist), nY = (float)(deltaY / dist), nZ = (float)(deltaZ / dist);

            float push = (float)(k_BALL_DIAMETRE - dist);
            float resX = (float)(nX * push), resY = (float)(nY * push), resZ = (float)(nZ * push);
            px[checkBall] = px[checkBall] + resX; py[checkBall] = py[checkBall] + resY; pz[checkBall] = pz[checkBall] + resZ;
            px[id] = px[id] - resX; py[id] = py[id] - resY; pz[id] = pz[id] - resZ;
            moved[checkBall] = 1;
            moved[id] = 1;

            float cuePrevX = vx[0], cuePrevZ = vz[0];

            float vdX = (float)(vx[id] - vx[checkBall]), vdY = (float)(vy[id] - vy[checkBall]), vdZ = (float)(vz[id] - vz[checkBall]);

            if ((float)((float)((float)(vdX * nX) + (float)(vdY * nY)) + (float)(vdZ * nZ)) < 0)
            {
                return;
            }

            if (isHandleCollison5_2)
            {
                handleCollision5_2(checkBall, id, nX, nY, nZ);
            }
            else
            {
                handleCollision7(checkBall, id, nX, nY, nZ);
            }

            float dot = (float)((float)((float)(vdX * nX) + (float)(vdY * nY)) + (float)(vdZ * nZ));
            int hitCount = hitSounds != null ? hitSounds.Length : 0;
            if (hitCount > 0)
            {
                float volume = dot < 0F ? 0F : (dot > 1F ? 1F : dot);
                play(id, hitSounds[id % (hitCount < 3 ? hitCount : 3)], volume);
            }

            if (table.isSnooker6Red)
            {
                if (!cueBallHasCollided && id == 0 && py[0] > 0)
                {
                    float biX = vx[id], biY = 0f, biZ = vz[id];
                    float bcX = vx[checkBall], bcY = 0f, bcZ = vz[checkBall];
                    float magId = Mathf.Sqrt((float)((float)(biX * biX) + (float)(biY * biY)) + (float)(biZ * biZ));
                    float magCheck = Mathf.Sqrt((float)((float)(bcX * bcX) + (float)(bcY * bcY)) + (float)(bcZ * bcZ));
                    float scale = (float)(magId / magCheck);
                    biX = (float)(biX * scale); biY = (float)(biY * scale); biZ = (float)(biZ * scale);
                    if (magCheck > 1E-05f)
                    {
                        bcX = (float)(bcX / magCheck); bcY = (float)(bcY / magCheck); bcZ = (float)(bcZ / magCheck);
                    }
                    else
                    {
                        bcX = 0f; bcY = 0f; bcZ = 0f;
                    }
                    float velDot = (float)((float)((float)(biX * bcX) + (float)(biY * bcY)) + (float)(biZ * bcZ));

                    bool dotBehind = (float)((float)((float)(cuePrevX * deltaX) + (float)(0f * deltaY)) + (float)(cuePrevZ * deltaZ)) < 0;

                    if (velDot > 1 || dotBehind)
                    {
                        table._TriggerJumpShotFoul();
                    }
                    cueBallHasCollided = true;
                }
            }
            storeAll();
            table._TriggerCollision(id, checkBall);
        }
    }

    private void handleCollision5_2(int i, int id, float nX, float nY, float nZ)
    {
        float e = k_BALL_E;
        float R = k_BALL_RADIUS;
        float M = k_BALL_MASS;
        float I = (float)((float)(2f * M) * (float)(R * R));

        float laIdX = (float)(-nX * R), laIdY = (float)(-nY * R), laIdZ = (float)(-nZ * R);
        float laIX = (float)(nX * R), laIY = (float)(nY * R), laIZ = (float)(nZ * R);

        float wIdX = wx[id], wIdY = wy[id], wIdZ = wz[id];
        float wIX = wx[i], wIY = wy[i], wIZ = wz[i];
        float cIdX = (float)((float)(wIdY * laIdZ) - (float)(wIdZ * laIdY)), cIdY = (float)((float)(wIdZ * laIdX) - (float)(wIdX * laIdZ)), cIdZ = (float)((float)(wIdX * laIdY) - (float)(wIdY * laIdX));
        float cIX = (float)((float)(wIY * laIZ) - (float)(wIZ * laIY)), cIY = (float)((float)(wIZ * laIX) - (float)(wIX * laIZ)), cIZ = (float)((float)(wIX * laIY) - (float)(wIY * laIX));
        float rvX = (float)((float)(vx[id] + cIdX) - (float)(vx[i] + cIX));
        float rvY = (float)((float)(vy[id] + cIdY) - (float)(vy[i] + cIY));
        float rvZ = (float)((float)(vz[id] + cIdZ) - (float)(vz[i] + cIZ));

        float J = (float)((float)((float)(1f + e) / 2f) * (float)((float)((float)(rvX * nX) + (float)(rvY * nY)) + (float)(rvZ * nZ)));
        float fnX = (float)(nX * J), fnY = (float)(nY * J), fnZ = (float)(nZ * J);

        vx[id] = vx[id] - fnX; vy[id] = vy[id] - fnY; vz[id] = vz[id] - fnZ;
        vx[i] = vx[i] + fnX; vy[i] = vy[i] + fnY; vz[i] = vz[i] + fnZ;

        float mu = (float)(muFactor_for_5_2 * (float)(9.951e-3f + (float)(0.108f * Mathf.Exp(-1.088f * (Mathf.Sqrt((float)((float)(fnX * fnX) + (float)(fnY * fnY)) + (float)(fnZ * fnZ)))))));
        float mu_s = 0.108f;

        float rn = (float)((float)((float)(rvX * nX) + (float)(rvY * nY)) + (float)(rvZ * nZ));
        float tfX = (float)(rvX - (float)(nX * rn)), tfY = (float)(rvY - (float)(nY * rn)), tfZ = (float)(rvZ - (float)(nZ * rn));

        if (tfX == 0f && tfY == 0f && tfZ == 0f)
        {
            return;
        }
        float tfMag = Mathf.Sqrt((float)((float)(tfX * tfX) + (float)(tfY * tfY)) + (float)(tfZ * tfZ));
        if (tfMag > 1E-05f)
        {
            tfX = (float)(tfX / tfMag); tfY = (float)(tfY / tfMag); tfZ = (float)(tfZ / tfMag);
        }
        else
        {
            tfX = 0f; tfY = 0f; tfZ = 0f;
        }

        float JT = (float)(-((float)((float)((float)(rvX * tfX) + (float)(rvY * tfY)) + (float)(rvZ * tfZ))) / 2f);

        float ftX, ftY, ftZ;
        float absJT = JT < 0f ? -JT : (float)(JT + 0f);
        if (absJT <= (float)(J * -mu_s))
        {
            ftX = (float)(tfX * JT); ftY = (float)(tfY * JT); ftZ = (float)(tfZ * JT);
        }
        else
        {
            float negJ = -J;
            float negMu = -mu;
            ftX = (float)((float)(tfX * negJ) * negMu); ftY = (float)((float)(tfY * negJ) * negMu); ftZ = (float)((float)(tfZ * negJ) * negMu);
        }

        vx[id] = vx[id] - ftX; vy[id] = vy[id] - ftY; vz[id] = vz[id] - ftZ;
        vx[i] = vx[i] + ftX; vy[i] = vy[i] + ftY; vz[i] = vz[i] + ftZ;

        float tIdX = (float)((float)(laIdY * ftZ) - (float)(laIdZ * ftY)), tIdY = (float)((float)(laIdZ * ftX) - (float)(laIdX * ftZ)), tIdZ = (float)((float)(laIdX * ftY) - (float)(laIdY * ftX));
        float tIX = (float)((float)(laIY * ftZ) - (float)(laIZ * ftY)), tIY = (float)((float)(laIZ * ftX) - (float)(laIX * ftZ)), tIZ = (float)((float)(laIX * ftY) - (float)(laIY * ftX));
        float invI = (float)(1f / I);

        wx[id] = wx[id] - (float)(tIdX * invI); wy[id] = wy[id] - (float)(tIdY * invI); wz[id] = wz[id] - (float)(tIdZ * invI);
        wx[i] = wx[i] + (float)(tIX * invI); wy[i] = wy[i] + (float)(tIY * invI); wz[i] = wz[i] + (float)(tIZ * invI);
    }

    private void handleCollision7(int i, int id, float nX, float nY, float nZ)
    {
        float e = k_BALL_E;
        float R = k_BALL_RADIUS;
        float M = k_BALL_MASS;
        float I = (float)((float)((2f / 5f) * M) * (float)(R * R));

        float wIdX = wx[id], wIdY = wy[id], wIdZ = wz[id];
        float wIX = wx[i], wIY = wy[i], wIZ = wz[i];

        float vrX = (float)(vx[id] - vx[i]), vrY = (float)(vy[id] - vy[i]), vrZ = (float)(vz[id] - vz[i]);

        float aX = (float)(-nX * R), aY = (float)(-nY * R), aZ = (float)(-nZ * R);
        float bX = (float)(nX * R), bY = (float)(nY * R), bZ = (float)(nZ * R);
        float c1X = (float)((float)(wIdY * aZ) - (float)(wIdZ * aY)), c1Y = (float)((float)(wIdZ * aX) - (float)(wIdX * aZ)), c1Z = (float)((float)(wIdX * aY) - (float)(wIdY * aX));
        float c2X = (float)((float)(wIY * bZ) - (float)(wIZ * bY)), c2Y = (float)((float)(wIZ * bX) - (float)(wIX * bZ)), c2Z = (float)((float)(wIX * bY) - (float)(wIY * bX));
        float vcX = (float)((float)(vrX + c1X) - c2X), vcY = (float)((float)(vrY + c1Y) - c2Y), vcZ = (float)((float)(vrZ + c1Z) - c2Z);

        float v_rel_normal = (float)((float)((float)(vcX * nX) + (float)(vcY * nY)) + (float)(vcZ * nZ));

        float vtX = (float)(vcX - (float)(v_rel_normal * nX)), vtY = (float)(vcY - (float)(v_rel_normal * nY)), vtZ = (float)(vcZ - (float)(v_rel_normal * nZ));
        float vtMag = Mathf.Sqrt((float)((float)(vtX * vtX) + (float)(vtY * vtY)) + (float)(vtZ * vtZ));

        float mu = (float)((float)((float)(9.951f * tenToMinus3) + (float)(0.108f * Mathf.Exp(-1.088f * vtMag))) * muFactor);

        float denomNormal = (float)(2f / M);
        float J_normal = (float)((float)(-((float)(1f + e)) * v_rel_normal) / denomNormal);

        float jn = (float)(J_normal / M);
        vx[id] = vx[id] + (float)(jn * nX); vy[id] = vy[id] + (float)(jn * nY); vz[id] = vz[id] + (float)(jn * nZ);
        vx[i] = vx[i] - (float)(jn * nX); vy[i] = vy[i] - (float)(jn * nY); vz[i] = vz[i] - (float)(jn * nZ);

        if (vtMag > 1e-6f)
        {
            float tX = (float)(vtX / vtMag), tY = (float)(vtY / vtMag), tZ = (float)(vtZ / vtMag);

            float ntX = (float)((float)(nY * tZ) - (float)(nZ * tY)), ntY = (float)((float)(nZ * tX) - (float)(nX * tZ)), ntZ = (float)((float)(nX * tY) - (float)(nY * tX));
            float ntSq = (float)((float)((float)(ntX * ntX) + (float)(ntY * ntY)) + (float)(ntZ * ntZ));
            float denomT = (float)((float)((float)((float)(1f / M) + (float)(1f / M)) + (float)((float)((float)(R * R) * ntSq) / I)) + (float)((float)((float)(R * R) * ntSq) / I));
            if ((denomT < 0f ? -denomT : denomT) < 1e-8f) denomT = 1e-8f;

            float vtDotT = (float)((float)((float)(vtX * tX) + (float)(vtY * tY)) + (float)(vtZ * tZ));
            float jt_needed = (float)(-vtDotT / denomT);
            float jt_max = (float)(mu * (J_normal < 0f ? -J_normal : J_normal));

            float jt_scalar = (jt_needed < 0f ? -jt_needed : jt_needed) <= jt_max ? jt_needed : (float)(-(vtDotT >= 0f ? 1f : -1f) * jt_max);

            float jtX = (float)(jt_scalar * tX), jtY = (float)(jt_scalar * tY), jtZ = (float)(jt_scalar * tZ);

            vx[id] = vx[id] + (float)(jtX / M); vy[id] = vy[id] + (float)(jtY / M); vz[id] = vz[id] + (float)(jtZ / M);
            vx[i] = vx[i] - (float)(jtX / M); vy[i] = vy[i] - (float)(jtY / M); vz[i] = vz[i] - (float)(jtZ / M);

            float cwX = (float)((float)(nY * jtZ) - (float)(nZ * jtY)), cwY = (float)((float)(nZ * jtX) - (float)(nX * jtZ)), cwZ = (float)((float)(nX * jtY) - (float)(nY * jtX));
            wx[id] = wx[id] + (float)((float)(R * cwX) / I); wy[id] = wy[id] + (float)((float)(R * cwY) / I); wz[id] = wz[id] + (float)((float)(R * cwZ) / I);
            wx[i] = wx[i] - (float)((float)(R * cwX) / I); wy[i] = wy[i] - (float)((float)(R * cwY) / I); wz[i] = wz[i] - (float)((float)(R * cwZ) / I);
        }
    }

    private bool updateVelocity(int id, float timeStep, bool hitWall, bool inPocket)
    {
        float t = timeStep;
        bool ballMoving = false;
        float frameGravity = (float)(k_GRAVITY * t);

        float g = k_GRAVITY;
        float R = k_BALL_RADIUS;
        float Rate = k_F_SPIN_RATE;
        float mu_spf = k_F_SPIN;
        float DARate;
        float mu_sp;
        float mu_s = k_F_SLIDE;
        float mu_r = k_F_ROLL;

        float Vx = vx[id], Vy = vy[id], Vz = vz[id];
        float Wx = wx[id], Wy = wy[id], Wz = wz[id];

        float vxzSq = (float)((float)((float)(Vx * Vx) + 0f * 0f) + (float)(Vz * Vz));
        float absWy = Wy < 0f ? -Wy : (float)(Wy + 0f);

        if (isDRate)
        {
            if (vxzSq < 0.0001f && absWy > 50f)
            {
                Rate = 300f;
            }
            else
            {
                Rate = k_F_SPIN_RATE;
            }

            DARate = (float)((float)((float)(2f * Rate) * R) / (float)(5f * g));
            mu_sp = DARate;
        }
        else
        {
            if (vxzSq < 0.0001f && absWy > 50f)
            {
                mu_spf = 0.3f;
            }
            else
            {
                mu_spf = k_F_SPIN;
            }
            mu_sp = mu_spf;
        }

        float floor = inBounds[id] != 0 || transitioning[id] != 0 ? 0 : k_RAIL_HEIGHT_UPPER;

        if (py[id] < floor + 0.001 && Vy <= 0 && !inPocket)
        {
            float negR = -R;
            float cX = (float)((float)(negR * Wz) - (float)(0f * Wy)), cY = (float)((float)(0f * Wx) - (float)(0f * Wz)), cZ = (float)((float)(0f * Wy) - (float)(negR * Wx));
            float u0x = (float)(Vx + cX), u0y = (float)(0f + cY), u0z = (float)(Vz + cZ);

            float absolute_u0 = Mathf.Sqrt((float)((float)(u0x * u0x) + (float)(u0y * u0y)) + (float)(u0z * u0z));

            if (absolute_u0 <= 0.1f)
            {
                float xzMag = Mathf.Sqrt(vxzSq);
                float nvX, nvY, nvZ;
                if (xzMag > 1E-05f)
                {
                    nvX = (float)(Vx / xzMag); nvY = (float)(0f / xzMag); nvZ = (float)(Vz / xzMag);
                }
                else
                {
                    nvX = 0f; nvY = 0f; nvZ = 0f;
                }
                float roll = (float)((float)(-mu_r * g) * t);
                Vx = (float)(Vx + (float)(nvX * roll)); Vy = (float)(Vy + (float)(nvY * roll)); Vz = (float)(Vz + (float)(nvZ * roll));

                Wx = (float)((float)(-Vz * 1f) / R);

                if (0.3f > (Wy < 0f ? -Wy : (float)(Wy + 0f)))
                {
                    Wy = 0.0f;
                }
                else
                {
                    float w_perp = (float)((float)((float)(5f * mu_sp) * g) / (float)(2f * R));
                    Wy = (float)(Wy - (float)((float)((Wy >= 0F ? 1F : -1F) * w_perp) * t));
                }

                Wz = (float)((float)(Vx * 1f) / R);

                if (vxzSq < 0.0001f && Mathf.Sqrt((float)((float)(Wx * Wx) + (float)(Wy * Wy)) + (float)(Wz * Wz)) < 0.04f)
                {
                    Wx = 0f; Wy = 0f; Wz = 0f;
                    Vx = 0f; Vy = 0f; Vz = 0f;
                }
                else
                {
                    ballMoving = true;
                }
            }
            else
            {
                float nvX = (float)(u0x / absolute_u0), nvY = (float)(u0y / absolute_u0), nvZ = (float)(u0z / absolute_u0);

                float slide = (float)((float)(-mu_s * g) * t);
                Vx = (float)(Vx + (float)(nvX * slide)); Vy = (float)(Vy + (float)(nvY * slide)); Vz = (float)(Vz + (float)(nvZ * slide));

                float spin = (float)((float)((float)((float)(-5.0f * mu_s) * g) / (float)(2.0f * R)) * t);
                float upX = (float)((float)(1f * nvZ) - (float)(0f * nvY)), upY = (float)((float)(0f * nvX) - (float)(0f * nvZ)), upZ = (float)((float)(0f * nvY) - (float)(1f * nvX));
                Wx = (float)(Wx + (float)(upX * spin)); Wy = (float)(Wy + (float)(upY * spin)); Wz = (float)(Wz + (float)(upZ * spin));

                if (0.3f > (Wy < 0f ? -Wy : (float)(Wy + 0f)))
                {
                    Wy = 0.0f;
                }
                else
                {
                    float w_perp_slide = (float)((float)((float)(5f * mu_sp) * g) / (float)(2f * R));
                    float eps = (float)((float)(0.589048f * (float)(sideSpinPatchInUse * R)) * (Wy < 0f ? -Wy : (float)(Wy + 0f)));
                    float slideSpinShare = (float)(eps / Mathf.Sqrt((float)(absolute_u0 * absolute_u0) + (float)(eps * eps)));
                    Wy = (float)(Wy - (float)((float)((float)((Wy >= 0F ? 1F : -1F) * w_perp_slide) * slideSpinShare) * t));
                }

                ballMoving = true;
            }
        }
        else
        {
            ballMoving = true;
        }

        float cpx = px[id], cpz = pz[id];
        float absX = cpx < 0f ? -cpx : (float)(cpx + 0f);
        float absZ = cpz < 0f ? -cpz : (float)(cpz + 0f);
        if (absX < (float)(k_TABLE_WIDTH + k_RAIL_DEPTH_WIDTH) && absZ < (float)(k_TABLE_HEIGHT + k_RAIL_DEPTH_HEIGHT))
        {
            if (py[id] < floor && !inPocket)
            {
                Vy = (float)(-Vy * K_BOUNCE_FACTOR);
                if (Vy < frameGravity)
                {
                    Vy = 0f;
                    py[id] = floor;
                }
                else
                {
                    py[id] = (float)(-((float)(py[id] - floor)) * K_BOUNCE_FACTOR) + floor;
                    if (Vy > 0.2 && !hitWall && bounceSounds != null && bounceSounds.Length > 0)
                    {
                        float volume = Vy < 0F ? 0F : (Vy > 1F ? 1F : Vy);
                        play(id, bounceSounds[UnityEngine.Random.Range(0, bounceSounds.Length)], volume);
                    }
                }
                if (transitioning[id] != 0)
                {
                    transitioning[id] = 0;
                    inBounds[id] = 1;
                }
            }
        }
        else
        {
            railX = px[id]; railY = py[id]; railZ = pz[id];
            if (absX > (float)(k_TABLE_WIDTH + k_RAIL_DEPTH_WIDTH))
            {
                railX = k_TABLE_WIDTH + k_RAIL_DEPTH_WIDTH;
                railX *= cpx >= 0F ? 1F : -1F;
            }
            if (absZ > (float)(k_TABLE_HEIGHT + k_RAIL_DEPTH_HEIGHT))
            {
                railZ = k_TABLE_HEIGHT + k_RAIL_DEPTH_HEIGHT;
                railZ *= cpz >= 0F ? 1F : -1F;
            }
            railY = k_RAIL_HEIGHT_UPPER - k_BALL_RADIUS;
            transitionCollision(id, ref Vx, ref Vy, ref Vz);
        }
        if (py[id] > 0 || inPocket)
            Vy = (float)(Vy - frameGravity);

        float Max = 250f;
        float negMax = -Max;
        if (Wx < negMax) Wx = negMax; else if (Wx > Max) Wx = Max;
        if (Wy < negMax) Wy = negMax; else if (Wy > Max) Wy = Max;
        if (Wz < negMax) Wz = negMax; else if (Wz > Max) Wz = Max;

        wx[id] = Wx; wy[id] = Wy; wz[id] = Wz;
        vx[id] = Vx; vy[id] = Vy; vz[id] = Vz;

        rotX[id] = rotX[id] - (float)(Wx * t);
        rotY[id] = rotY[id] - (float)(Wy * t);
        rotZ[id] = rotZ[id] - (float)(Wz * t);

        return ballMoving;
    }

    private bool transitionCollision(int id, ref float sX, ref float sY, ref float sZ)
    {
        float deltaX = (float)(railX - px[id]), deltaY = (float)(railY - py[id]), deltaZ = (float)(railZ - pz[id]);
        float dist = Mathf.Sqrt((float)((float)(deltaX * deltaX) + (float)(deltaY * deltaY)) + (float)(deltaZ * deltaZ));
        if (dist < k_BALL_RADIUS)
        {
            float nX = (float)(deltaX / dist), nY = (float)(deltaY / dist), nZ = (float)(deltaZ / dist);

            float push = (float)(k_BALL_RADIUS - dist);
            px[id] = px[id] - (float)(nX * push); py[id] = py[id] - (float)(nY * push); pz[id] = pz[id] - (float)(nZ * push);

            float dot = (float)((float)((float)(sX * nX) + (float)(sY * nY)) + (float)(sZ * nZ));

            sX = sX - (float)(nX * dot); sY = sY - (float)(nY * dot); sZ = sZ - (float)(nZ * dot);
            return true;
        }
        return false;
    }

    private bool transitionCollisionBall(int id)
    {
        float sX = vx[id], sY = vy[id], sZ = vz[id];
        bool hit = transitionCollision(id, ref sX, ref sY, ref sZ);
        vx[id] = sX; vy[id] = sY; vz[id] = sZ;
        return hit;
    }

    private void bounceCushion(int id, float nX, float nY, float nZ, bool isPocketBounce)
    {
        if (isMatModel)
        {
            mathavanCushionModel(id, nX, nY, nZ, isPocketBounce);
            return;
        }

        float railCollisionHeight = (float)(py[id] + k_BALL_RADIUS);
        if (railCollisionHeight < k_RAIL_HEIGHT_LOWER)
            railCollisionHeight = (float)(k_RAIL_HEIGHT_LOWER - railCollisionHeight);
        else if (railCollisionHeight > k_RAIL_HEIGHT_UPPER)
            railCollisionHeight = (float)(k_RAIL_HEIGHT_UPPER - railCollisionHeight);
        else
            railCollisionHeight = 0;

        float normalizedHeight = (float)(railCollisionHeight / k_BALL_RADIUS);

        if ((normalizedHeight < 0f ? -normalizedHeight : (float)(normalizedHeight + 0f)) > 1)
        {
            return;
        }

        if ((float)((float)((float)(tvx * nX) + (float)(tvy * nY)) + (float)(tvz * nZ)) > 0.0f)
        {
            return;
        }

        angleAxis(Mathf.Atan2(-nZ, -nX) * Mathf.Rad2Deg, 0f, 1f, 0f);
        float rqX = rqx, rqY = rqy, rqZ = rqz, rqW = rqw;
        rotate(rqX, rqY, rqZ, rqW, tvx, tvy, tvz);
        float Vx = qrx, Vz = qrz;
        rotate(rqX, rqY, rqZ, rqW, twx, twy, twz);
        float Wx = qrx, Wy = qry, Wz = qrz;

        float k, k_A, k_B, c, s_x, s_z;

        const float e = 0.7f;

        k_A = (float)(7f / (float)(2f * k_BALL_MASS));
        k_B = (float)(1f / k_BALL_MASS);

        const float cosA = 0.95976971915f;
        const float sinA = 0.28078832987f;

        const float sinA2 = sinA * sinA;
        const float cosA2 = cosA * cosA;

        float v1x = (float)((float)(-Vx * ((((2.0f / 7.0f) * sinA2) * cosA2) + (1 + e))) - (float)((float)((float)((2.0f / 7.0f) * k_BALL_RADIUS) * sinA) * Wz));
        float v1z = (float)((float)((float)((5.0f / 7.0f) * Vz) + (float)((float)((2.0f / 7.0f) * k_BALL_RADIUS) * (float)((float)(Wx * sinA) - (float)(Wy * cosA)))) - Vz);
        float v1y = 0.0f;

        s_x = (float)((float)(Vx * sinA) + Wz);
        s_z = (float)((float)(-Vz - (float)(Wy * cosA)) + (float)(Wx * sinA));

        k = (float)(s_z * (5f / 7f));

        c = (float)(Vx * cosA);

        float w1x = (float)(k * sinA);
        float w1z = (float)((float)(5.0f / (float)(2.0f * k_BALL_MASS)) * (float)((float)(-s_x / k_A) + (float)((float)((float)((float)(sinA * c) * 1.79f) / k_B) * (cosA - sinA))));
        float w1y = (float)(k * cosA);

        rotate(-rqX, -rqY, -rqZ, rqW, v1x, v1y, v1z);
        tvx = tvx + qrx; tvy = tvy + qry; tvz = tvz + qrz;
        rotate(-rqX, -rqY, -rqZ, rqW, w1x, w1y, w1z);
        twx = twx + qrx; twy = twy + qry; twz = twz + qrz;
    }

    private void mathavanCushionModel(int id, float nX, float nY, float nZ, bool isPocketBounce)
    {
        float R = k_BALL_RADIUS;
        float M = k_BALL_MASS;
        float e = k_E_C;
        float h = k_RAIL_HEIGHT_LOWER;

        float ballCenter = (float)(py[id] + R);
        if (ballCenter > k_RAIL_HEIGHT_LOWER)
        {
            float ballUpperContactHeight = (float)(k_RAIL_HEIGHT_UPPER + R);
            float lerpT = (float)((float)(ballCenter - k_RAIL_HEIGHT_LOWER) / (float)(ballUpperContactHeight - k_RAIL_HEIGHT_LOWER));
            float clamped = lerpT < 0F ? 0F : (lerpT > 1F ? 1F : lerpT);
            h = (float)(k_RAIL_HEIGHT_LOWER + (float)((float)(k_RAIL_HEIGHT_UPPER - k_RAIL_HEIGHT_LOWER) * clamped));
        }

        float P = (float)(h - (float)(py[id] + R));
        float slope = (float)(P / R);
        slope = slope < -1f ? -1f : (slope > 1f ? 1f : slope);
        float theta = Mathf.Asin(slope);
        theta = theta < -0.45f ? -0.45f : (theta > 0.45f ? 0.45f : theta);
        float sinT = Mathf.Sin(theta);
        float cosT = Mathf.Cos(theta);

        float NX = nX, NZ = -nZ;
        float tX = NZ, tZ = -NX;
        float tMag = Mathf.Sqrt((float)(tX * tX) + (float)(tZ * tZ));
        if (tMag > 1E-05f)
        {
            tX = (float)(tX / tMag);
            tZ = (float)(tZ / tMag);
        }
        else
        {
            tX = 0f;
            tZ = 0f;
        }

        lookRotationFlat(NX, NZ);
        float fX = rqx, fY = rqy, fZ = rqz, fW = rqw;
        float tilt = (float)(-((float)(sinT * Mathf.Rad2Deg)) + 15f);
        bool tilted = false;
        if (nearAxis(tX, tZ, 0f, 1f) || nearAxis(tX, tZ, 0f, -1f))
        {
            angleAxis(tilt, tX, 0f, tZ);
            tilted = true;
        }
        else if (nearAxis(tX, tZ, 1f, 0f) || nearAxis(tX, tZ, -1f, 0f))
        {
            angleAxis(tilt, -tX, 0f, -tZ);
            tilted = true;
        }
        if (tilted)
        {
            float bx = rqx, by = rqy, bz = rqz, bw = rqw;
            float ax = fX, ay = fY, az = fZ, aw = fW;
            fX = (float)((float)((float)((float)(aw * bx) + (float)(ax * bw)) + (float)(ay * bz)) - (float)(az * by));
            fY = (float)((float)((float)((float)(aw * by) + (float)(ay * bw)) + (float)(az * bx)) - (float)(ax * bz));
            fZ = (float)((float)((float)((float)(aw * bz) + (float)(az * bw)) + (float)(ax * by)) - (float)(ay * bx));
            fW = (float)((float)((float)((float)(aw * bw) - (float)(ax * bx)) - (float)(ay * by)) - (float)(az * bz));
        }

        rotate(fX, fY, fZ, fW, tvx, tvy, tvz);
        float Vy = qry;
        cmVx = qrx; cmVz = qrz;
        rotate(fX, fY, fZ, fW, twx, twy, twz);
        cmWx = qrx; cmWy = qry; cmWz = qrz;

        cmM = M; cmR = R; cmSin = sinT; cmCos = cosT;
        cmMUw = K_F_CUSHION;
        cmMUs = k_F_SLIDE;

        float work = cushionCompression();

        if (isPocketBounce)
        {
            e = (float)(e * k_POCKET_RESTITUTION);
        }
        cushionRestitution((float)(e * e) * work);

        rotate(-fX, -fY, -fZ, fW, cmVx, Vy, cmVz);
        tvx = qrx; tvy = qry; tvz = qrz;
        rotate(-fX, -fY, -fZ, fW, cmWx, cmWy, cmWz);
        twx = qrx; twy = qry; twz = qrz;
    }

    private bool nearAxis(float x, float z, float ax, float az)
    {
        float dx = (float)(x - ax), dz = (float)(z - az);
        return (float)((float)(dx * dx) + (float)(dz * dz)) < 9.99999944E-11f;
    }

    private float cushionCompression()
    {
        float totalWork = 0f;
        int steps = 0;
        float absVz = cmVz < 0f ? -cmVz : (float)(cmVz + 0f);
        float deltaP = k_CUSHION_DELTA_P;
        float stepCap = (float)((float)(cmM * absVz) / kMinCollisionSteps);
        if (stepCap < deltaP) deltaP = stepCap;
        if (deltaP < 0.000000001f) deltaP = 0.000000001f;

        while (cmVz > 0f && steps < k_CUSHION_MAX_STEPS)
        {
            cushionStep(cmVx, cmVz, cmWx, cmWy, cmWz, deltaP);
            float nextDeltaWork = (float)((float)((float)(deltaP * 0.5f) * (float)((cmVz < 0f ? -cmVz : (float)(cmVz + 0f)) + (cnVz < 0f ? -cnVz : (float)(cnVz + 0f)))) * cmCos);

            if (cnVz <= 0f)
            {
                float rVx = cmVx, rVz = cmVz, rWx = cmWx, rWy = cmWy, rWz = cmWz;
                float rWork = totalWork;
                float rdp = deltaP;
                for (int i = 0; i < 8; i++)
                {
                    rdp = (float)(rdp / 2f);
                    float vzBefore = rVz;
                    cushionStep(rVx, rVz, rWx, rWy, rWz, rdp);
                    if (cnVz <= 0f) continue;
                    rVx = cnVx; rVz = cnVz; rWx = cnWx; rWy = cnWy; rWz = cnWz;
                    rWork = (float)(rWork + (float)((float)((float)(rdp * 0.5f) * (float)((vzBefore < 0f ? -vzBefore : (float)(vzBefore + 0f)) + (rVz < 0f ? -rVz : (float)(rVz + 0f)))) * cmCos));
                }
                cmVx = rVx; cmVz = rVz; cmWx = rWx; cmWy = rWy; cmWz = rWz;
                return rWork;
            }

            cmVx = cnVx; cmVz = cnVz; cmWx = cnWx; cmWy = cnWy; cmWz = cnWz;
            totalWork = (float)(totalWork + nextDeltaWork);
            steps++;
        }
        return totalWork;
    }

    private void cushionRestitution(float targetWork)
    {
        float totalWork = 0f;
        int steps = 0;
        float deltaP = k_CUSHION_DELTA_P;
        float stepCap = (float)(Mathf.Sqrt((float)(2f * cmM) * (targetWork > 0f ? targetWork : 0f)) / kMinCollisionSteps);
        if (stepCap < deltaP) deltaP = stepCap;
        if (deltaP < 0.000000001f) deltaP = 0.000000001f;

        while (totalWork < targetWork && steps < k_CUSHION_MAX_STEPS)
        {
            cushionStep(cmVx, cmVz, cmWx, cmWy, cmWz, deltaP);
            float absVz = cmVz < 0f ? -cmVz : (float)(cmVz + 0f);
            float nextDeltaWork = (float)((float)((float)(deltaP * 0.5f) * (float)(absVz + (cnVz < 0f ? -cnVz : (float)(cnVz + 0f)))) * cmCos);

            if ((float)(totalWork + nextDeltaWork) > targetWork)
            {
                float refine = (float)((float)(targetWork - totalWork) / (float)(absVz * cmCos));
                cushionStep(cmVx, cmVz, cmWx, cmWy, cmWz, refine);
                cmVx = cnVx; cmVz = cnVz; cmWx = cnWx; cmWy = cnWy; cmWz = cnWz;
                return;
            }

            cmVx = cnVx; cmVz = cnVz; cmWx = cnWx; cmWy = cnWy; cmWz = cnWz;
            totalWork = (float)(totalWork + nextDeltaWork);
            steps++;
        }
    }

    private void cushionStep(float Vx, float Vz, float Wx, float Wy, float Wz, float deltaP)
    {
        float R = cmR, sinT = cmSin, cosT = cmCos, MUw = cmMUw, MUs = cmMUs, M = cmM;

        float v_xI = (float)((float)(Vx + (float)((float)(Wz * R) * sinT)) - (float)((float)(Wy * R) * cosT));
        float v_zI = (float)((float)(-Vz * sinT) + (float)(Wx * R));
        float v_xC = (float)(Vx - (float)(Wz * R));
        float v_zC = (float)(Vz + (float)(Wx * R));

        float cI = 1f, sI = 0f, cC = 1f, sC = 0f;
        float magI = (float)((float)(v_xI * v_xI) + (float)(v_zI * v_zI));
        float magC = (float)((float)(v_xC * v_xC) + (float)(v_zC * v_zC));
        if (magI <= float.MaxValue && magC <= float.MaxValue)
        {
            if (magI > 0f)
            {
                magI = Mathf.Sqrt(magI);
                cI = (float)(v_xI / magI);
                sI = (float)(v_zI / magI);
            }
            if (magC > 0f)
            {
                magC = Mathf.Sqrt(magC);
                cC = (float)(v_xC / magC);
                sC = (float)(v_zC / magC);
            }
        }

        float common = (float)(sinT + (float)((float)(MUw * sI) * cosT));

        cnVx = Vx - (float)((float)((float)(1f / M) * (float)((float)(MUw * cI) + (float)((float)(MUs * cC) * common))) * deltaP);
        cnVz = Vz - (float)((float)((float)(1f / M) * (float)((float)(cosT - (float)((float)(MUw * sinT) * sI)) + (float)((float)(MUs * sC) * common))) * deltaP);

        float factor = (float)(5f / (float)((float)(2f * M) * R));
        cnWx = Wx + (float)((float)(-factor * (float)((float)(MUw * sI) + (float)((float)(MUs * sC) * common))) * deltaP);
        cnWz = Wz + (float)((float)(-factor * (float)((float)((float)(MUw * cI) * sinT) - (float)((float)(MUs * cC) * common))) * deltaP);
        cnWy = Wy + (float)((float)((float)((float)(factor * MUw) * cI) * cosT) * deltaP);
    }

    private bool _phy_ball_pockets(int id, bool is4ball)
    {
        inPocketBounds[id] = 0;
        float Ax = px[id], Ay = py[id], Az = pz[id];
        float aX = Ax < 0f ? -Ax : (float)(Ax + 0f);
        float aY = 0f;
        float aZ = Az < 0f ? -Az : (float)(Az + 0f);

        if (!is4ball)
        {
            float e1x = (float)(aX - vEx), e1y = (float)(aY - vEy), e1z = (float)(aZ - vEz);
            float e2x = (float)(aX - vE2x), e2y = (float)(aY - vE2y), e2z = (float)(aZ - vE2z);
            if ((float)((float)((float)(e1x * e1x) + (float)(e1y * e1y)) + (float)(e1z * e1z)) < k_INNER_RADIUS_CORNER_SQ && (float)((float)((float)(e2x * e2x) + (float)(e2y * e2y)) + (float)(e2z * e2z)) < k_INNER_RADIUS_CORNER_SQ2)
            {
                inPocketBounds[id] = 1;
                if (Ay < -k_BALL_RADIUS)
                {
                    triggerPocketBall(id, false);
                    pocketedTime = Time.time;
                    return true;
                }
                else if (Ay < 0.001f)
                {
                    if (closest_vE)
                    {
                        pocketEdgeTransition(id, Ax, Ay, Az, aX, aY, aZ, vE2x, vE2y, vE2z, k_INNER_RADIUS_CORNER2);
                    }
                    else
                    {
                        pocketEdgeTransition(id, Ax, Ay, Az, aX, aY, aZ, vEx, vEy, vEz, k_INNER_RADIUS_CORNER);
                    }
                }
            }

            float f1x = (float)(aX - vFx), f1y = (float)(aY - vFy), f1z = (float)(aZ - vFz);
            float f2x = (float)(aX - vF2x), f2y = (float)(aY - vF2y), f2z = (float)(aZ - vF2z);
            if ((float)((float)((float)(f1x * f1x) + (float)(f1y * f1y)) + (float)(f1z * f1z)) < k_INNER_RADIUS_SIDE_SQ && (float)((float)((float)(f2x * f2x) + (float)(f2y * f2y)) + (float)(f2z * f2z)) < k_INNER_RADIUS_SIDE_SQ2)
            {
                inPocketBounds[id] = 1;
                if (Ay < -k_BALL_RADIUS)
                {
                    triggerPocketBall(id, false);
                    pocketedTime = Time.time;
                    return true;
                }
                else if (Ay < 0.001f)
                {
                    if (closest_vF)
                    {
                        pocketEdgeTransition(id, Ax, Ay, Az, aX, aY, aZ, vF2x, vF2y, vF2z, k_INNER_RADIUS_SIDE2);
                    }
                    else
                    {
                        pocketEdgeTransition(id, Ax, Ay, Az, aX, aY, aZ, vFx, vFy, vFz, k_INNER_RADIUS_SIDE);
                    }
                }
            }
        }

        if (aZ > tableEdgeY)
        {
            if (aZ > tableBoundsY || (Ay < 0 && inPocketBounds[id] == 0))
            {
                table._TriggerBallFallOffFoul();
                triggerPocketBall(id, true);
                pocketedTime = Time.time;
                return true;
            }
        }

        if (aX > tableEdgeX)
        {
            if (aX > tableBoundsX || (Ay < 0 && inPocketBounds[id] == 0))
            {
                table._TriggerBallFallOffFoul();
                triggerPocketBall(id, true);
                pocketedTime = Time.time;
                return true;
            }
        }
        return false;
    }

    private void pocketEdgeTransition(int id, float Ax, float Ay, float Az, float aX, float aY, float aZ, float ppX, float ppY, float ppZ, float radius)
    {
        float sx = Ax >= 0F ? 1F : -1F;
        float sz = Az >= 0F ? 1F : -1F;
        float rdX = (float)(aX - ppX), rdY = 0f, rdZ = (float)(aZ - ppZ);
        if ((float)((float)((float)(aX * rdX) + (float)(aY * rdY)) + (float)(aZ * rdZ)) < 0)
        {
            float rdMag = Mathf.Sqrt((float)((float)(rdX * rdX) + (float)(rdY * rdY)) + (float)(rdZ * rdZ));
            float ndX, ndY, ndZ;
            if (rdMag > 1E-05f)
            {
                ndX = (float)(rdX / rdMag); ndY = (float)(rdY / rdMag); ndZ = (float)(rdZ / rdMag);
            }
            else
            {
                ndX = 0f; ndY = 0f; ndZ = 0f;
            }
            railX = (float)(ppX + (float)(ndX * radius)) * sx;
            railY = (float)(ppY + (float)(ndY * radius)) * 1f;
            railZ = (float)(ppZ + (float)(ndZ * radius)) * sz;
            float negR = -k_BALL_RADIUS;
            railY = negR < Ay ? negR : Ay;
            transitionCollisionBall(id);
        }
    }

    private bool _phy_ball_table_carom(int id)
    {
        if (py[id] > k_RAIL_HEIGHT_UPPER)
        {
            inBounds[id] = 0;
            return false;
        }
        bool shouldBounce = false;
        float sx = px[id] >= 0F ? 1F : -1F;
        float sz = pz[id] >= 0F ? 1F : -1F;
        float npX = (float)(px[id] * sx), npY = (float)(py[id] * 1f), npZ = (float)(pz[id] * sz);
        float NX = 0f, NY = 0f, NZ = 0f;

        tvx = vx[id]; tvy = vy[id]; tvz = vz[id];
        twx = wx[id]; twy = wy[id]; twz = wz[id];

        if (npX > caromEdgeX)
        {
            npX = caromEdgeX;
            NX = -1f; NY = 0f; NZ = 0f;
            bounceCushion(id, NX * sx, NY * sx, NZ * sx, false);
            shouldBounce = true;
        }

        if (npZ > caromEdgeZ)
        {
            npZ = caromEdgeZ;
            NX = 0f; NY = 0f; NZ = -1f;
            bounceCushion(id, NX * sz, NY * sz, NZ * sz, false);
            shouldBounce = true;
        }
        if (shouldBounce)
        {
            if (inBounds[id] != 0)
            {
                px[id] = npX * sx; py[id] = npY * 1f; pz[id] = npZ * sz;
                vx[id] = tvx; vy[id] = tvy; vz[id] = tvz;
                wx[id] = twx; wy[id] = twy; wz[id] = twz;
                table._TriggerBounceCushion(id);
                inBounds[id] = 1;
            }
            else
            {
                shouldBounce = false;
                float posX = (float)(npX * sx), posY = (float)(npY * 1f), posZ = (float)(npZ * sz);

                float mdX = (float)(px[id] - posX), mdY = (float)(py[id] - posY), mdZ = (float)(pz[id] - posZ);
                float moveDistanceMag = Mathf.Sqrt((float)((float)(mdX * mdX) + (float)(mdY * mdY)) + (float)(mdZ * mdZ));
                transitioning[id] = moveDistanceMag < k_BALL_RADIUS ? 1 : 0;
                float ndX, ndY, ndZ;
                if (moveDistanceMag > 1E-05f)
                {
                    ndX = (float)(mdX / moveDistanceMag); ndY = (float)(mdY / moveDistanceMag); ndZ = (float)(mdZ / moveDistanceMag);
                }
                else
                {
                    ndX = 0f; ndY = 0f; ndZ = 0f;
                }
                railX = posX + (float)(ndX * k_BALL_RADIUS);
                railY = posY + (float)(ndY * k_BALL_RADIUS);
                railZ = posZ + (float)(ndZ * k_BALL_RADIUS);
                railY = k_RAIL_HEIGHT_UPPER - k_BALL_RADIUS;
            }
        }
        else
        {
            transitioning[id] = 0;
            inBounds[id] = 1;
        }

        if (transitioning[id] != 0)
        {
            shouldBounce = transitionCollisionBall(id);
        }
        if (shouldBounce)
        {
            int csl = cushionSounds != null ? cushionSounds.Length : 0;
            if (csl > 0)
            {
                float bounceVolume = (float)((float)((float)(NX * (float)(tvx * sx)) + (float)(NY * (float)(tvy * 1f))) + (float)(NZ * (float)(tvz * sz)));
                if (bounceVolume > 0.5f)
                {
                    float v = (float)(bounceVolume - 0.5f);
                    play(id, cushionSounds[UnityEngine.Random.Range(0, csl - 1)], v < 0F ? 0F : (v > 1F ? 1F : v));
                }
            }
        }
        return shouldBounce;
    }

    private bool _phy_ball_table_std(int id)
    {
        if (py[id] > k_RAIL_HEIGHT_UPPER)
        {
            inBounds[id] = 0;
        }
        bool shouldBounce = false;

        float NX = 0f, NY = 0f, NZ = 0f;
        float atvX, atvY, atvZ;
        float dot;

        tvx = vx[id]; tvy = vy[id]; tvz = vz[id];
        twx = wx[id]; twy = wy[id]; twz = wz[id];

        float sx = px[id] >= 0F ? 1F : -1F;
        float sz = pz[id] >= 0F ? 1F : -1F;
        float npX = (float)(px[id] * sx), npY = (float)(py[id] * 1f), npZ = (float)(pz[id] * sz);
        float prX = (float)(npX + k_BALL_RADIUS);
        float prZ = (float)(npZ + k_BALL_RADIUS);

        if (npX > vAx)
        {
            if (npX > (float)(npZ + k_MINOR_REGION_CONST))
            {
                if (npZ < vCz)
                {
                    if (npX > (float)(k_TABLE_WIDTH - k_BALL_RADIUS))
                    {
                        npX = (float)(k_TABLE_WIDTH - k_BALL_RADIUS);
                        NX = -1f; NY = 0f; NZ = 0f;
                        bounceCushion(id, NX * sx, NY * 1f, NZ * sz, false);
                        shouldBounce = true;
                    }
                }
                else
                {
                    atvX = (float)(npX - vCx); atvY = (float)(npY - npY); atvZ = (float)(npZ - vCz);

                    if ((float)((float)((float)(atvX * BYx) + (float)(atvY * BYy)) + (float)(atvZ * BYz)) > 0.0f)
                    {
                        float mag = Mathf.Sqrt((float)((float)(atvX * atvX) + (float)(atvY * atvY)) + (float)(atvZ * atvZ));
                        if (mag < r_k_CUSHION_RADIUS)
                        {
                            if (mag > 1E-05f)
                            {
                                NX = (float)(atvX / mag); NY = (float)(atvY / mag); NZ = (float)(atvZ / mag);
                            }
                            else
                            {
                                NX = 0f; NY = 0f; NZ = 0f;
                            }
                            float y = npY;
                            npX = (float)(vCx + (float)(NX * r_k_CUSHION_RADIUS)); npZ = (float)(vCz + (float)(NZ * r_k_CUSHION_RADIUS));
                            npY = y;

                            bounceCushion(id, NX * sx, NY * 1f, NZ * sz, false);
                            shouldBounce = true;
                        }
                    }
                    else
                    {
                        atvX = (float)(npX - pQx); atvY = (float)(npY - pQy); atvZ = (float)(npZ - pQz);

                        if ((float)((float)((float)(CZNx * atvX) + (float)(CZNy * atvY)) + (float)(CZNz * atvZ)) < k_BALL_RADIUS)
                        {
                            dot = (float)((float)((float)(atvX * CZx) + (float)(atvY * CZy)) + (float)(atvZ * CZz));
                            float y = npY;
                            npX = (float)((float)(pQx + (float)(CZx * dot)) + (float)(CZNx * k_BALL_RADIUS));
                            npZ = (float)((float)(pQz + (float)(CZz * dot)) + (float)(CZNz * k_BALL_RADIUS));
                            npY = y;
                            NX = CZNx; NY = CZNy; NZ = CZNz;

                            bounceCushion(id, NX * sx, NY * 1f, NZ * sz, false);
                            shouldBounce = true;
                        }
                        if (furthest_vE)
                        {
                            if (pocketJaw(id, ref npX, ref npY, ref npZ, ref NX, ref NY, ref NZ, sx, sz, vE2x, vE2y, vE2z, k_INNER_RADIUS_CORNER_SQ2, k_INNER_RADIUS_CORNER2, false)) shouldBounce = true;
                        }
                        else
                        {
                            if (pocketJaw(id, ref npX, ref npY, ref npZ, ref NX, ref NY, ref NZ, sx, sz, vEx, vEy, vEz, k_INNER_RADIUS_CORNER_SQ, k_INNER_RADIUS_CORNER, false)) shouldBounce = true;
                        }
                    }
                }
            }
            else
            {
                if (npX < vBx)
                {
                    if (prZ > pNz)
                    {
                        atvX = (float)(npX - vAx); atvY = (float)(npY - vAy); atvZ = (float)(npZ - vAz);
                        float svX = (float)(tvx * sx), svZ = (float)(tvz * sz);
                        float vX = -svZ, vY = 0.0f, vZ = svX;

                        if (npZ > vAz)
                        {
                            if ((float)((float)((float)(vX * atvX) + (float)(vY * atvY)) + (float)(vZ * atvZ)) > 0.0f)
                            {
                                atvX = (float)(npX - pLx); atvY = (float)(npY - pLy); atvZ = (float)(npZ - pLz);

                                dot = (float)((float)((float)(atvX * ADx) + (float)(atvY * ADy)) + (float)(atvZ * ADz));
                                npX = (float)(pLx + (float)(ADx * dot)); npY = (float)(pLy + (float)(ADy * dot)); npZ = (float)(pLz + (float)(ADz * dot));
                                NX = ADNx; NY = ADNy; NZ = ADNz;
                                bounceCushion(id, NX * sx, NY * 1f, NZ * sz, false);
                                shouldBounce = true;
                            }
                            else
                            {
                                npZ = (float)(pNz - k_BALL_RADIUS);
                                NX = 0f; NY = 0f; NZ = -1f;
                                bounceCushion(id, NX * sx, NY * 1f, NZ * sz, false);
                                shouldBounce = true;
                            }
                        }
                        else
                        {
                            npZ = (float)(pNz - k_BALL_RADIUS);
                            NX = 0f; NY = 0f; NZ = -1f;

                            bounceCushion(id, NX * sx, NY * 1f, NZ * sz, false);
                            shouldBounce = true;
                        }
                    }
                }
                else
                {
                    atvX = (float)(npX - vBx); atvY = (float)(npY - npY); atvZ = (float)(npZ - vBz);

                    if ((float)((float)((float)(atvX * BYx) + (float)(atvY * BYy)) + (float)(atvZ * BYz)) > 0.0f)
                    {
                        float mag = Mathf.Sqrt((float)((float)(atvX * atvX) + (float)(atvY * atvY)) + (float)(atvZ * atvZ));
                        if (mag < r_k_CUSHION_RADIUS)
                        {
                            if (mag > 1E-05f)
                            {
                                NX = (float)(atvX / mag); NY = (float)(atvY / mag); NZ = (float)(atvZ / mag);
                            }
                            else
                            {
                                NX = 0f; NY = 0f; NZ = 0f;
                            }
                            float y = npY;
                            npX = (float)(vBx + (float)(NX * r_k_CUSHION_RADIUS)); npZ = (float)(vBz + (float)(NZ * r_k_CUSHION_RADIUS));
                            npY = y;

                            bounceCushion(id, NX * sx, NY * 1f, NZ * sz, false);
                            shouldBounce = true;
                        }
                    }
                    else
                    {
                        atvX = (float)(npX - pPx); atvY = (float)(npY - pPy); atvZ = (float)(npZ - pPz);

                        if ((float)((float)((float)(BYNx * atvX) + (float)(BYNy * atvY)) + (float)(BYNz * atvZ)) < k_BALL_RADIUS)
                        {
                            dot = (float)((float)((float)(atvX * BYx) + (float)(atvY * BYy)) + (float)(atvZ * BYz));
                            float y = npY;
                            npX = (float)((float)(pPx + (float)(BYx * dot)) + (float)(BYNx * k_BALL_RADIUS));
                            npZ = (float)((float)(pPz + (float)(BYz * dot)) + (float)(BYNz * k_BALL_RADIUS));
                            npY = y;
                            NX = BYNx; NY = BYNy; NZ = BYNz;

                            bounceCushion(id, NX * sx, NY * 1f, NZ * sz, false);
                            shouldBounce = true;
                        }
                        if (furthest_vE)
                        {
                            if (pocketJaw(id, ref npX, ref npY, ref npZ, ref NX, ref NY, ref NZ, sx, sz, vE2x, vE2y, vE2z, k_INNER_RADIUS_CORNER_SQ2, k_INNER_RADIUS_CORNER2, false)) shouldBounce = true;
                        }
                        else
                        {
                            if (pocketJaw(id, ref npX, ref npY, ref npZ, ref NX, ref NY, ref NZ, sx, sz, vEx, vEy, vEz, k_INNER_RADIUS_CORNER_SQ, k_INNER_RADIUS_CORNER, false)) shouldBounce = true;
                        }
                    }
                }
            }
        }
        else
        {
            atvX = (float)(npX - vAx); atvY = (float)(npY - npY); atvZ = (float)(npZ - vAz);

            if ((float)((float)((float)(atvX * ADx) + (float)(atvY * ADy)) + (float)(atvZ * ADz)) > 0.0f)
            {
                atvX = (float)(npX - vDx); atvY = (float)(npY - npY); atvZ = (float)(npZ - vDz);

                if ((float)((float)((float)(atvX * ADx) + (float)(atvY * ADy)) + (float)(atvZ * ADz)) > 0.0f)
                {
                    if (npZ > pKz)
                    {
                        if (prX > pKx)
                        {
                            npX = (float)(pKx - k_BALL_RADIUS);
                            NX = 1f; NY = -0f; NZ = -0f;

                            bounceCushion(id, NX * sx, NY * 1f, NZ * sz, false);
                            shouldBounce = true;
                        }
                        if (furthest_vF)
                        {
                            if (pocketJaw(id, ref npX, ref npY, ref npZ, ref NX, ref NY, ref NZ, sx, sz, vF2x, vF2y, vF2z, k_INNER_RADIUS_SIDE_SQ2, k_INNER_RADIUS_SIDE2, true)) shouldBounce = true;
                        }
                        else
                        {
                            if (pocketJaw(id, ref npX, ref npY, ref npZ, ref NX, ref NY, ref NZ, sx, sz, vFx, vFy, vFz, k_INNER_RADIUS_SIDE_SQ, k_INNER_RADIUS_SIDE, true)) shouldBounce = true;
                        }
                    }
                    else
                    {
                        float mag = Mathf.Sqrt((float)((float)(atvX * atvX) + (float)(atvY * atvY)) + (float)(atvZ * atvZ));
                        if (mag < r_k_CUSHION_RADIUS)
                        {
                            if (mag > 1E-05f)
                            {
                                NX = (float)(atvX / mag); NY = (float)(atvY / mag); NZ = (float)(atvZ / mag);
                            }
                            else
                            {
                                NX = 0f; NY = 0f; NZ = 0f;
                            }
                            float y = npY;
                            npX = (float)(vDx + (float)(NX * r_k_CUSHION_RADIUS)); npZ = (float)(vDz + (float)(NZ * r_k_CUSHION_RADIUS));
                            npY = y;

                            bounceCushion(id, NX * sx, NY * 1f, NZ * sz, false);
                            shouldBounce = true;
                        }
                    }
                }
                else
                {
                    atvX = (float)(npX - pLx); atvY = (float)(npY - pLy); atvZ = (float)(npZ - pLz);

                    if ((float)((float)((float)(ADNx * atvX) + (float)(ADNy * atvY)) + (float)(ADNz * atvZ)) < k_BALL_RADIUS)
                    {
                        dot = (float)((float)((float)(atvX * ADx) + (float)(atvY * ADy)) + (float)(atvZ * ADz));
                        float y = npY;
                        npX = (float)((float)(pLx + (float)(ADx * dot)) + (float)(ADNx * k_BALL_RADIUS));
                        npZ = (float)((float)(pLz + (float)(ADz * dot)) + (float)(ADNz * k_BALL_RADIUS));
                        npY = y;
                        NX = ADNx; NY = ADNy; NZ = ADNz;

                        bounceCushion(id, NX * sx, NY * 1f, NZ * sz, false);
                        shouldBounce = true;
                    }
                }
            }
            else
            {
                float mag = Mathf.Sqrt((float)((float)(atvX * atvX) + (float)(atvY * atvY)) + (float)(atvZ * atvZ));
                if (mag < r_k_CUSHION_RADIUS)
                {
                    if (mag > 1E-05f)
                    {
                        NX = (float)(atvX / mag); NY = (float)(atvY / mag); NZ = (float)(atvZ / mag);
                    }
                    else
                    {
                        NX = 0f; NY = 0f; NZ = 0f;
                    }
                    float y = npY;
                    npX = (float)(vAx + (float)(NX * r_k_CUSHION_RADIUS)); npZ = (float)(vAz + (float)(NZ * r_k_CUSHION_RADIUS));
                    npY = y;

                    bounceCushion(id, NX * sx, NY * 1f, NZ * sz, false);
                    shouldBounce = true;
                }
            }
        }
        if (shouldBounce)
        {
            if ((float)((float)((float)(tvx * (float)(NX * sx)) + (float)(tvy * (float)(NY * 1f))) + (float)(tvz * (float)(NZ * sz))) < 0)
            {
                if (inBounds[id] != 0)
                {
                    inBounds[id] = 0;
                    transitioning[id] = 1;
                }
            }
            if (inBounds[id] != 0)
            {
                px[id] = npX * sx; py[id] = npY * 1f; pz[id] = npZ * sz;
                vx[id] = tvx; vy[id] = tvy; vz[id] = tvz;
                wx[id] = twx; wy[id] = twy; wz[id] = twz;
                table._TriggerBounceCushion(id);
                inBounds[id] = 1;
                transitioning[id] = 0;
            }
            else
            {
                shouldBounce = false;
                float posX = (float)(npX * sx), posY = (float)(npY * 1f), posZ = (float)(npZ * sz);

                float mdX = (float)(px[id] - posX), mdY = (float)(py[id] - posY), mdZ = (float)(pz[id] - posZ);
                float moveDistanceMag = Mathf.Sqrt((float)((float)(mdX * mdX) + (float)(mdY * mdY)) + (float)(mdZ * mdZ));
                transitioning[id] = moveDistanceMag < k_BALL_RADIUS ? 1 : 0;
                float ndX, ndY, ndZ;
                if (moveDistanceMag > 1E-05f)
                {
                    ndX = (float)(mdX / moveDistanceMag); ndY = (float)(mdY / moveDistanceMag); ndZ = (float)(mdZ / moveDistanceMag);
                }
                else
                {
                    ndX = 0f; ndY = 0f; ndZ = 0f;
                }
                railX = posX + (float)(ndX * k_BALL_RADIUS);
                railY = posY + (float)(ndY * k_BALL_RADIUS);
                railZ = posZ + (float)(ndZ * k_BALL_RADIUS);
                railY = k_RAIL_HEIGHT_UPPER - k_BALL_RADIUS;
            }
        }
        else
        {
            transitioning[id] = 0;
            inBounds[id] = 1;
        }

        if (transitioning[id] != 0)
        {
            shouldBounce = transitionCollisionBall(id);
        }

        if (shouldBounce)
        {
            if ((float)((float)((float)(tvx * (float)(NX * sx)) + (float)(tvy * (float)(NY * 1f))) + (float)(tvz * (float)(NZ * sz))) < 0)
            {
                if (inBounds[id] != 0)
                {
                    inBounds[id] = 0;
                    transitioning[id] = 1;
                }
            }
            int csl = cushionSounds != null ? cushionSounds.Length : 0;
            if (csl > 0)
            {
                float bounceVolume = (float)((float)((float)(NX * (float)(tvx * sx)) + (float)(NY * (float)(tvy * 1f))) + (float)(NZ * (float)(tvz * sz)));
                if (bounceVolume > 0.5f)
                {
                    float v = (float)(bounceVolume - 0.5f);
                    play(id, cushionSounds[UnityEngine.Random.Range(0, csl - 1)], v < 0F ? 0F : (v > 1F ? 1F : v));
                }
            }
        }
        return shouldBounce;
    }

    private bool pocketJaw(int id, ref float npX, ref float npY, ref float npZ, ref float NX, ref float NY, ref float NZ, float sx, float sz,
        float cpX, float cpY, float cpZ, float radiussq, float radius, bool sidePocket)
    {
        float tpX = (float)(npX - cpX), tpY = cpY, tpZ = (float)(npZ - cpZ);
        float facing = sidePocket ? (float)((float)((float)(tpX * cpX) + (float)(tpY * cpY)) + (float)(tpZ * cpZ)) : (float)((float)((float)(tpX * 1f) + (float)(tpY * 0f)) + (float)(tpZ * 1f));
        if (facing > 0)
        {
            if ((float)((float)((float)((float)(tpX * tpX) + (float)(tpY * tpY)) + (float)(tpZ * tpZ)) + k_BALL_DSQR) > radiussq)
            {
                float mag = Mathf.Sqrt((float)((float)(tpX * tpX) + (float)(tpY * tpY)) + (float)(tpZ * tpZ));
                float pnX, pnY, pnZ;
                if (mag > 1E-05f)
                {
                    pnX = (float)(tpX / mag); pnY = (float)(tpY / mag); pnZ = (float)(tpZ / mag);
                }
                else
                {
                    pnX = 0f; pnY = 0f; pnZ = 0f;
                }
                float y = npY;
                float inset = (float)(radius - k_BALL_RADIUS);
                npX = cpX + (float)(pnX * inset); npY = cpY + (float)(pnY * inset); npZ = cpZ + (float)(pnZ * inset);
                npY = y;
                NX = -pnX; NY = -pnY; NZ = -pnZ;

                bounceCushion(id, NX * sx, NY * 1f, NZ * sz, true);
                return true;
            }
        }
        return false;
    }

    public void _InitConstants()
    {
        maxDelta = BasisPlatformShim.IsMobileGpu ? k_MAX_DELTA_MOBILE : k_MAX_DELTA;
        k_TABLE_WIDTH = table.k_TABLE_WIDTH;
        k_TABLE_HEIGHT = table.k_TABLE_HEIGHT;
        k_POCKET_WIDTH_CORNER = table.k_POCKET_WIDTH_CORNER;
        k_POCKET_HEIGHT_CORNER = table.k_POCKET_HEIGHT_CORNER;
        k_POCKET_RADIUS_SIDE = table.k_POCKET_RADIUS_SIDE;
        k_POCKET_DEPTH_SIDE = table.k_POCKET_DEPTH_SIDE;
        k_INNER_RADIUS_CORNER = table.k_INNER_RADIUS_CORNER;
        k_INNER_RADIUS_CORNER_SQ = k_INNER_RADIUS_CORNER * k_INNER_RADIUS_CORNER;
        k_INNER_RADIUS_SIDE = table.k_INNER_RADIUS_SIDE;
        k_INNER_RADIUS_SIDE_SQ = k_INNER_RADIUS_SIDE * k_INNER_RADIUS_SIDE;
        k_INNER_RADIUS_CORNER2 = table.k_INNER_RADIUS_CORNER2;
        k_INNER_RADIUS_CORNER_SQ2 = k_INNER_RADIUS_CORNER2 * k_INNER_RADIUS_CORNER2;
        k_INNER_RADIUS_SIDE2 = table.k_INNER_RADIUS_SIDE2;
        k_INNER_RADIUS_SIDE_SQ2 = k_INNER_RADIUS_SIDE2 * k_INNER_RADIUS_SIDE2;
        k_CUSHION_RADIUS = table.k_CUSHION_RADIUS;
        k_FACING_ANGLE_CORNER = table.k_FACING_ANGLE_CORNER;
        k_FACING_ANGLE_SIDE = table.k_FACING_ANGLE_SIDE;
        k_BALL_DIAMETRE = table.k_BALL_DIAMETRE;
        k_BALL_RADIUS = table.k_BALL_RADIUS;
        float epsilon = 0.000002f;
        k_BALL_DIAMETRESQ = k_BALL_DIAMETRE * k_BALL_DIAMETRE;
        k_BALL_DSQRPE = k_BALL_DIAMETRESQ - epsilon;
        k_BALL_DSQR = k_BALL_DIAMETRE * k_BALL_DIAMETRE;
        k_BALL_RSQR = k_BALL_RADIUS * k_BALL_RADIUS;
        k_BALL_MASS = table.k_BALL_MASS;
        float hanRho = 0.003682f, hanMass = 0.230f, hanRadius = 0.03275f;
        float hanScale = Mathf.Pow((float)(k_BALL_MASS * k_BALL_RADIUS) / (float)(hanMass * hanRadius), 1f / 3f);
        float patch = (float)((float)(hanRho * hanScale) / k_BALL_RADIUS);
        sideSpinPatchInUse = patch < 0f ? 0f : (patch > 1f ? 1f : patch);

        Vector3 cornerPocket = table.k_vE;
        Vector3 cornerPocket2 = table.k_vE2;
        Vector3 sidePocket = table.k_vF;
        Vector3 sidePocket2 = table.k_vF2;
        vEx = cornerPocket.x; vEy = 0; vEz = cornerPocket.z;
        vE2x = cornerPocket2.x; vE2y = 0; vE2z = cornerPocket2.z;
        vFx = sidePocket.x; vFy = 0; vFz = sidePocket.z;
        vF2x = sidePocket2.x; vF2y = 0; vF2z = sidePocket2.z;
        float magE = Mathf.Sqrt((float)((float)(vEx * vEx) + (float)(vEy * vEy)) + (float)(vEz * vEz));
        float magE2 = Mathf.Sqrt((float)((float)(vE2x * vE2x) + (float)(vE2y * vE2y)) + (float)(vE2z * vE2z));
        float magF = Mathf.Sqrt((float)((float)(vFx * vFx) + (float)(vFy * vFy)) + (float)(vFz * vFz));
        float magF2 = Mathf.Sqrt((float)((float)(vF2x * vF2x) + (float)(vF2y * vF2y)) + (float)(vF2z * vF2z));
        furthest_vE = (float)(magE + k_INNER_RADIUS_CORNER) > (float)(magE2 + k_INNER_RADIUS_CORNER2);
        furthest_vF = (float)(magF + k_INNER_RADIUS_SIDE) > (float)(magF2 + k_INNER_RADIUS_SIDE2);
        closest_vE = (float)(magE - k_INNER_RADIUS_CORNER) < (float)(magE2 - k_INNER_RADIUS_CORNER2);
        closest_vF = (float)(magF - k_INNER_RADIUS_SIDE) < (float)(magF2 - k_INNER_RADIUS_SIDE2);

        k_RAIL_HEIGHT_UPPER = table.k_RAIL_HEIGHT_UPPER;
        k_RAIL_HEIGHT_LOWER_CACHED = table.k_RAIL_HEIGHT_LOWER;
        k_RAIL_DEPTH_WIDTH = table.k_RAIL_DEPTH_WIDTH;
        k_RAIL_DEPTH_HEIGHT = table.k_RAIL_DEPTH_HEIGHT;
        useRailLower = table.useRailLower;
        k_F_SLIDE = table.k_F_SLIDE;
        k_F_ROLL = table.k_F_ROLL;
        k_F_SPIN = table.k_F_SPIN;
        k_F_SPIN_RATE = table.k_F_SPIN_RATE;
        isDRate = table.isDRate;
        K_BOUNCE_FACTOR = table.K_BOUNCE_FACTOR;
        isMatModel = table.isMatModel;
        k_E_C = table.k_E_C;
        isDynamicRestitution = table.isDynamicRestitution;
        isCushionFrictionConstant = table.isCushionFrictionConstant;
        k_Cushion_MU = table.k_Cushion_MU;
        k_BALL_E = table.k_BALL_E;
        muFactor = table.muFactor;
        k_POCKET_RESTITUTION = table.k_POCKET_RESTITUTION;

        r_k_CUSHION_RADIUS = k_CUSHION_RADIUS + k_BALL_RADIUS;
        vertRadiusSQRPE = (float)(r_k_CUSHION_RADIUS * r_k_CUSHION_RADIUS) - 0.000002f;
        vertRadius = Mathf.Sqrt(vertRadiusSQRPE);
        tenToMinus3 = Mathf.Pow(10, -3);
        k_BALL_RADIUS_SQRPE = (float)(k_BALL_RADIUS * k_BALL_RADIUS) - 0.000002f;

        Collider[] collider = table.GetComponentsInChildren<Collider>();
        for (int i = 0; i < collider.Length; i++)
        {
            collider[i].enabled = true;
        }

        k_MINOR_REGION_CONST = k_TABLE_WIDTH - k_TABLE_HEIGHT;

        vAx = k_POCKET_RADIUS_SIDE;
        vAz = k_TABLE_HEIGHT + k_CUSHION_RADIUS;

        vBx = k_TABLE_WIDTH;
        vBz = k_TABLE_HEIGHT + k_CUSHION_RADIUS;

        vCx = k_TABLE_WIDTH + k_CUSHION_RADIUS;
        vCz = k_TABLE_HEIGHT;

        angleAxis(-k_FACING_ANGLE_SIDE, 0f, 1f, 0f);
        rotate(rqx, rqy, rqz, rqw, k_POCKET_DEPTH_SIDE, 0f, 0f);
        vDx = vAx + qrx; vDy = vAy + qry; vDz = vAz + qrz;

        angleAxis(k_FACING_ANGLE_CORNER, 0f, 1f, 0f);
        rotate(rqx, rqy, rqz, rqw, -.2f, 0f, 0f);
        float vYx = (float)(vBx + qrx), vYy = (float)(vBy + qry), vYz = (float)(vBz + qrz);

        angleAxis(-k_FACING_ANGLE_CORNER, 0f, 1f, 0f);
        rotate(rqx, rqy, rqz, rqw, 0f, 0f, -.2f);
        float vZx = (float)(vCx + qrx), vZy = (float)(vCy + qry), vZz = (float)(vCz + qrz);

        float adX = (float)(vDx - vAx), adY = (float)(vDy - vAy), adZ = (float)(vDz - vAz);
        float adMag = Mathf.Sqrt((float)((float)(adX * adX) + (float)(adY * adY)) + (float)(adZ * adZ));
        if (adMag > 1E-05f) { ADx = adX / adMag; ADy = adY / adMag; ADz = adZ / adMag; } else { ADx = 0f; ADy = 0f; ADz = 0f; }
        ADNx = -ADz;
        ADNz = ADx;

        float byX = (float)(vBx - vYx), byY = (float)(vBy - vYy), byZ = (float)(vBz - vYz);
        float byMag = Mathf.Sqrt((float)((float)(byX * byX) + (float)(byY * byY)) + (float)(byZ * byZ));
        if (byMag > 1E-05f) { BYx = byX / byMag; BYy = byY / byMag; BYz = byZ / byMag; } else { BYx = 0f; BYy = 0f; BYz = 0f; }
        BYNx = -BYz;
        BYNz = BYx;

        float czX = (float)(vCx - vZx), czY = (float)(vCy - vZy), czZ = (float)(vCz - vZz);
        float czMag = Mathf.Sqrt((float)((float)(czX * czX) + (float)(czY * czY)) + (float)(czZ * czZ));
        if (czMag > 1E-05f) { CZx = czX / czMag; CZy = czY / czMag; CZz = czZ / czMag; } else { CZx = 0f; CZy = 0f; CZz = 0f; }
        CZNx = CZz;
        CZNz = -CZx;

        pNx = vAx; pNy = vAy; pNz = vAz;
        pNz -= k_CUSHION_RADIUS;

        pLx = vDx + (float)(ADNx * k_CUSHION_RADIUS); pLy = vDy + (float)(ADNy * k_CUSHION_RADIUS); pLz = vDz + (float)(ADNz * k_CUSHION_RADIUS);

        pKx = vDx; pKy = vDy; pKz = vDz;
        pKx -= k_CUSHION_RADIUS;

        float pOx = vBx, pOy = vBy, pOz = vBz;
        pOz = (float)(pOz - k_CUSHION_RADIUS);
        pPx = vBx + (float)(BYNx * k_CUSHION_RADIUS); pPy = vBy + (float)(BYNy * k_CUSHION_RADIUS); pPz = vBz + (float)(BYNz * k_CUSHION_RADIUS);
        pQx = vCx + (float)(CZNx * k_CUSHION_RADIUS); pQy = vCy + (float)(CZNy * k_CUSHION_RADIUS); pQz = vCz + (float)(CZNz * k_CUSHION_RADIUS);

        pRx = vCx; pRy = vCy; pRz = vCz;
        pRx -= k_CUSHION_RADIUS;

        tableEdgeX = (float)(k_TABLE_WIDTH + k_RAIL_DEPTH_WIDTH) + k_BALL_RADIUS;
        tableEdgeY = (float)(k_TABLE_HEIGHT + k_RAIL_DEPTH_HEIGHT) + k_BALL_RADIUS;
        tableBoundsX = max3(
            (float)(k_TABLE_WIDTH + k_RAIL_DEPTH_WIDTH) + k_BALL_RADIUS,
            furthest_vE ? ((float)(vE2x + k_INNER_RADIUS_CORNER2)) : ((float)(vEx + k_INNER_RADIUS_CORNER)),
            furthest_vF ? ((float)(vF2x + k_INNER_RADIUS_SIDE2)) : ((float)(vFx + k_INNER_RADIUS_SIDE))
        );
        tableBoundsY = max3(
            (float)(k_TABLE_HEIGHT + k_RAIL_DEPTH_HEIGHT) + k_BALL_RADIUS,
            furthest_vE ? ((float)(vE2z + k_INNER_RADIUS_CORNER2)) : ((float)(vEz + k_INNER_RADIUS_CORNER)),
            furthest_vF ? ((float)(vF2z + k_INNER_RADIUS_SIDE2)) : ((float)(vFz + k_INNER_RADIUS_SIDE))
        );

        caromEdgeX = pRx - k_BALL_RADIUS;
        caromEdgeZ = pOz - k_BALL_RADIUS;

        float pMx = (float)(vAx + (float)(ADNx * k_CUSHION_RADIUS));

        float sideXdifA = (float)(vAx - pMx);
        float sideXdifD = (float)(vDx - pMx);
        float sideXdifN = (float)(pNx - pMx);
        float sideXdifL = (float)(pLx - pMx);
        float sideXdifK = (float)(pKx - pMx);
        pNx += k_POCKET_RADIUS_SIDE;
        pMx = pNx;
        vAx = pMx + sideXdifA;
        vDx = pMx + sideXdifD;
        pNx = pMx + sideXdifN;
        pLx = pMx + sideXdifL;
        pKx = pMx + sideXdifK;

        float widthXdifB = (float)(vBx - pPx);
        pOx = (float)(pOx - k_POCKET_WIDTH_CORNER);
        pPx = pOx;
        vBx = pPx + widthXdifB;

        float heightZdifC = (float)(vCz - pQz);
        pRz -= k_POCKET_HEIGHT_CORNER;
        pQz = pRz;
        vCz = pQz + heightZdifC;

        vertX[0] = vAx; vertY[0] = vAy; vertZ[0] = vAz;
        vertX[1] = -vAx; vertY[1] = vAy; vertZ[1] = vAz;
        vertX[2] = vBx; vertY[2] = vBy; vertZ[2] = vBz;
        vertX[3] = vCx; vertY[3] = vCy; vertZ[3] = vCz;
        vertX[4] = vDx; vertY[4] = vDy; vertZ[4] = vDz;
    }

    private float max3(float a, float b, float c)
    {
        float m = a;
        if (b > m) m = b;
        if (c > m) m = c;
        return m;
    }

    private void angleAxis(float degrees, float ax, float ay, float az)
    {
        float mag = Mathf.Sqrt((float)((float)(ax * ax) + (float)(ay * ay)) + (float)(az * az));
        if (mag < 1E-06f)
        {
            rqx = 0f; rqy = 0f; rqz = 0f; rqw = 1f;
            return;
        }
        float half = (float)((float)(degrees * Mathf.Deg2Rad) * 0.5f);
        float s = (float)(Mathf.Sin(half) / mag);
        rqx = ax * s; rqy = ay * s; rqz = az * s; rqw = Mathf.Cos(half);
    }

    private void lookRotationFlat(float x, float z)
    {
        float mag = Mathf.Sqrt((float)(x * x) + (float)(z * z));
        rqx = 0f; rqz = 0f;
        if (mag < 1E-06f)
        {
            rqy = 0f; rqw = 1f;
            return;
        }
        x = (float)(x / mag); z = (float)(z / mag);
        if (z > -0.5f)
        {
            rqw = Mathf.Sqrt((float)(1f + z) * 0.5f);
            rqy = x / (float)(rqw * 2f);
        }
        else
        {
            rqy = Mathf.Sqrt((float)(1f - z) * 0.5f);
            if (x < 0f)
            {
                rqy = -rqy;
            }
            rqw = x / (float)(rqy * 2f);
        }
    }

    private void fromBack(float x, float y, float z)
    {
        float mag = Mathf.Sqrt((float)((float)(x * x) + (float)(y * y)) + (float)(z * z));
        rqz = 0f;
        if (mag < 1E-06f)
        {
            rqx = 0f; rqy = 0f; rqw = 1f;
            return;
        }
        float w = (float)(1f - (float)(z / mag));
        if (w < 1E-06f)
        {
            rqx = 1f; rqy = 0f; rqw = 0f;
            return;
        }
        float cx = (float)(y / mag), cy = -((float)(x / mag));
        float n = Mathf.Sqrt((float)((float)(cx * cx) + (float)(cy * cy)) + (float)(w * w));
        rqx = cx / n; rqy = cy / n; rqw = w / n;
    }

    private void rotate(float qx, float qy, float qz, float qw, float ax, float ay, float az)
    {
        float x2 = (float)(qx * 2F), y2 = (float)(qy * 2F), z2 = (float)(qz * 2F);
        float xx = (float)(qx * x2), yy = (float)(qy * y2), zz = (float)(qz * z2);
        float xy = (float)(qx * y2), xz = (float)(qx * z2), yz = (float)(qy * z2);
        float wx2 = (float)(qw * x2), wy2 = (float)(qw * y2), wz2 = (float)(qw * z2);
        qrx = (float)((float)((float)(1F - (float)(yy + zz)) * ax) + (float)((float)(xy - wz2) * ay)) + (float)((float)(xz + wy2) * az);
        qry = (float)((float)((float)(xy + wz2) * ax) + (float)((float)(1F - (float)(xx + zz)) * ay)) + (float)((float)(yz - wx2) * az);
        qrz = (float)((float)((float)(xz - wy2) * ax) + (float)((float)(yz + wx2) * ay)) + (float)((float)(1F - (float)(xx + yy)) * az);
    }

    public void _ResetSimulationVariables()
    {
        jumpShotFlewOver = cueBallHasCollided = false;
        BasisVectorArrayShim.Split(table.ballsP, px, py, pz);
        for (int i = 0; i < ballCount; i++)
        {
            inBounds[i] = py[i] == 0 ? 1 : 0;
            inPocketBounds[i] = 0;
            transitioning[i] = 0;
        }

        if (useRailLower)
        {
            k_RAIL_HEIGHT_LOWER = k_RAIL_HEIGHT_LOWER_CACHED;
        }
        else
        {
            switch (table.gameModeLocal)
            {
                case 0:
                    k_RAIL_HEIGHT_LOWER = k_BALL_DIAMETRE * 0.635f;
                    break;
                case 1:
                    k_RAIL_HEIGHT_LOWER = k_BALL_DIAMETRE * 0.635f;
                    break;
                case 2:
                    k_RAIL_HEIGHT_LOWER = k_BALL_DIAMETRE * 0.6504065040650407f;
                    break;
                case 3:
                    k_RAIL_HEIGHT_LOWER = k_BALL_DIAMETRE * 0.6504065040650407f;
                    break;
                case 4:
                    k_RAIL_HEIGHT_LOWER = k_BALL_DIAMETRE * 0.7f;
                    break;
            }
        }
    }

    private bool isCueBallTouching()
    {
        uint skip;
        if (table.is8Ball || table.isSnooker6Red) skip = 0x1u;
        else if (table.is9Ball) skip = 0xFC01u;
        else skip = 0x1FFFu;
        Vector3[] positions = table.ballsP;
        return BasisSphereCastShim.FirstOverlap(positions[0], positions, skip, k_BALL_DSQR) >= 0;
    }

    private void tickCue()
    {
        GameObject cuetip = table.activeCue._GetCuetip();
        Transform tip = cuetip.transform;

        Vector3 lpos = table_Surface.InverseTransformPoint(tip.position);
        float l2x = lpos.x, l2y = lpos.y, l2z = lpos.z;

        if (table.canPlayLocal)
        {
            bool isContact = false;

            if (table.isReposition)
            {
                Transform marker = table.markerObj.transform;
                marker.position = balls[0].transform.position + new Vector3(0, k_BALL_RADIUS, 0);
                marker.localScale = Vector3.one * .3f;
                isContact = isCueBallTouching();
                if (markerMaterial == null) markerMaterial = table.markerObj.GetComponent<MeshRenderer>().material;
                markerMaterial.SetColor("_Color", isContact ? markerColorNo : markerColorYes);
            }

            Vector3 cueball = table.ballsP[0];
            float cbx = cueball.x, cby = cueball.y, cbz = cueball.z;

            if (table.canHitCueBall && !isContact)
            {
                float sweep_time_ball = (float)((float)((float)((float)(cbx - cueLlposX) * cueDirX) + (float)((float)(cby - cueLlposY) * cueDirY)) + (float)((float)(cbz - cueLlposZ) * cueDirZ));
                float bx = (float)(cueLlposX - l2x), by = (float)(cueLlposY - l2y), bz = (float)(cueLlposZ - l2z);

                if (sweep_time_ball > 0.0f && sweep_time_ball < Mathf.Sqrt((float)((float)(bx * bx) + (float)(by * by)) + (float)(bz * bz)))
                {
                    l2x = (float)(cueLlposX + (float)(cueDirX * sweep_time_ball));
                    l2y = (float)(cueLlposY + (float)(cueDirY * sweep_time_ball));
                    l2z = (float)(cueLlposZ + (float)(cueDirZ * sweep_time_ball));
                }

                float tx = (float)(l2x - cbx), ty = (float)(l2y - cby), tz = (float)(l2z - cbz);
                if ((float)((float)((float)(tx * tx) + (float)(ty * ty)) + (float)(tz * tz)) < k_BALL_RSQR)
                {
                    float fx = (float)(l2x - cueLlposX), fy = (float)(l2y - cueLlposY), fz = (float)(l2z - cueLlposZ);
                    float V0 = Mathf.Min(Mathf.Sqrt((float)((float)(fx * fx) + (float)(fy * fy)) + (float)(fz * fz)) / Time.fixedDeltaTime, 999.0f);
                    applyPhysics(V0);

                    table._TriggerCueBallHit();
                }
            }
            else
            {
                Vector3 forward = tip.forward;
                Vector3 vdir = space.InverseTransformVector(forward);
                cueDirX = vdir.x; cueDirY = vdir.y; cueDirZ = vdir.z;

                float[] r = ray;
                r[BasisSphereCastShim.RayOriginX] = l2x;
                r[BasisSphereCastShim.RayOriginY] = l2y;
                r[BasisSphereCastShim.RayOriginZ] = l2z;
                r[BasisSphereCastShim.RayDirectionX] = cueDirX;
                r[BasisSphereCastShim.RayDirectionY] = cueDirY;
                r[BasisSphereCastShim.RayDirectionZ] = cueDirZ;
                if (BasisSphereCastShim.RaySphere(r, cbx, cby, cbz, k_BALL_RSQR))
                {
                    cueHitX = r[BasisSphereCastShim.RayHitX]; cueHitY = r[BasisSphereCastShim.RayHitY]; cueHitZ = r[BasisSphereCastShim.RayHitZ];
                    if (!table.noGuidelineLocal)
                    {
                        table.guideline.SetActive(true);
                        table.devhit.SetActive(true);
                        table.guideline2.SetActive(table.isPracticeMode);
                    }
                    if (table.markerObj.activeSelf) { table.markerObj.SetActive(false); }

                    Vector3 q = table_Surface.InverseTransformDirection(forward);
                    Vector3 up = table_Surface.up;
                    solveCueContact(q.x, q.y, q.z, cbx, cby, cbz, up.x, up.y, up.z);
                    table.devhit.transform.localPosition = new Vector3(cueQX, cueQY, cueQZ);

                    float a = cueA, b = cueB, c = cueC, cosTheta = cueCos, sinTheta = cueSin;

                    float V0 = 5;
                    float k_CUE_MASS = 0.5f;
                    float F = (float)((float)((float)(2 * k_BALL_MASS) * V0) / (float)((float)(1 + (float)(k_BALL_MASS / k_CUE_MASS)) + (float)((float)(5 / (float)(2 * k_BALL_RADIUS)) * (float)((float)((float)((float)(a * a) + (float)((float)(b * b) * (float)(cosTheta * cosTheta))) + (float)((float)(c * c) * (float)(sinTheta * sinTheta))) - (float)((float)((float)((float)(2 * b) * c) * cosTheta) * sinTheta)))));

                    float vy0 = (float)((float)(-F / k_BALL_MASS) * cosTheta);
                    float vz0 = (float)((float)(-F / k_BALL_MASS) * sinTheta);

                    float m_e = 0.02f;

                    float aOverR = (float)(a / k_BALL_RADIUS);
                    float alpha = (float)((float)(-Mathf.Atan(
                       (float)((float)((float)(5f / 2f * a) / k_BALL_RADIUS) * Mathf.Sqrt(1f - (float)(aOverR * aOverR))) /
                       (float)((float)(1 + (float)(k_BALL_MASS / m_e)) + (float)(5f / 2f * (float)(1f - (float)(aOverR * aOverR))))
                    ) * 180) / Mathf.PI);

                    fromBack(cueJX, cueJY, cueJZ);
                    rotate(rqx, rqy, rqz, rqw, -0f, vz0, -vy0);
                    angleAxis(alpha, up.x, up.y, up.z);
                    rotate(rqx, rqy, rqz, rqw, qrx, qry, qrz);

                    cue_fdir = Mathf.Atan2(qrz, qrx);

                    Transform guide = table.guideline.transform;
                    guide.localPosition = cueball;
                    guide.localEulerAngles = new Vector3(0.0f, -cue_fdir * Mathf.Rad2Deg, 0.0f);
                    Transform guide2 = table.guideline2.transform;
                    guide2.localPosition = cueball;
                    guide2.rotation = Quaternion.Euler(new Vector3(0.0f, tip.eulerAngles.y - 90, 0.0f));
                }
                else
                {
                    if (!table.markerObj.activeSelf && table.isReposition) { table.markerObj.SetActive(true); }
                    table.devhit.SetActive(false);
                    table.guideline.SetActive(false);
                    table.guideline2.SetActive(false);
                }
            }
        }

        cueLlposX = l2x; cueLlposY = l2y; cueLlposZ = l2z;
    }

    private void solveCueContact(float qx, float qy, float qz, float ox, float oy, float oz, float ux, float uy, float uz)
    {
        float upSq = (float)((float)((float)(ux * ux) + (float)(uy * uy)) + (float)(uz * uz));
        if (upSq < float.Epsilon)
        {
            cueJX = -qx; cueJY = -qy; cueJZ = -qz;
        }
        else
        {
            float dot = (float)((float)((float)(qx * ux) + (float)(qy * uy)) + (float)(qz * uz));
            cueJX = -((float)(qx - (float)((float)(ux * dot) / upSq))); cueJY = -((float)(qy - (float)((float)(uy * dot) / upSq))); cueJZ = -((float)(qz - (float)((float)(uz * dot) / upSq)));
        }

        float ix = (float)((float)(cueJY * uz) - (float)(cueJZ * uy));
        float iy = (float)((float)(cueJZ * ux) - (float)(cueJX * uz));
        float iz = (float)((float)(cueJX * uy) - (float)(cueJY * ux));
        float iMag = Mathf.Sqrt((float)((float)(ix * ix) + (float)(iy * iy)) + (float)(iz * iz));
        float nx, ny, nz;
        if (iMag > 1E-05f)
        {
            nx = (float)(ix / iMag); ny = (float)(iy / iMag); nz = (float)(iz / iMag);
        }
        else
        {
            nx = 0f; ny = 0f; nz = 0f;
        }
        float planeDistance = -((float)((float)((float)(nx * ox) + (float)(ny * oy)) + (float)(nz * oz)));

        float Qx = cueHitX, Qy = cueHitY, Qz = cueHitZ;
        float rx = (float)(Qx - ox), ry = (float)(Qy - oy), rz = (float)(Qz - oz);
        float qSq = (float)((float)((float)(qx * qx) + (float)(qy * qy)) + (float)(qz * qz));
        float fx, fy, fz;
        if (qSq < float.Epsilon)
        {
            fx = rx; fy = ry; fz = rz;
        }
        else
        {
            float dot = (float)((float)((float)(rx * qx) + (float)(ry * qy)) + (float)(rz * qz));
            fx = (float)(rx - (float)((float)(qx * dot) / qSq)); fy = (float)(ry - (float)((float)(qy * dot) / qSq)); fz = (float)(rz - (float)((float)(qz * dot) / qSq));
        }
        float fMag = Mathf.Sqrt((float)((float)(fx * fx) + (float)(fy * fy)) + (float)(fz * fz));
        if ((float)(fMag / k_BALL_RADIUS) > CueMaxHitRadius)
        {
            float tx, ty, tz;
            if (fMag > 1E-05f)
            {
                tx = (float)(fx / fMag); ty = (float)(fy / fMag); tz = (float)(fz / fMag);
            }
            else
            {
                tx = 0f; ty = 0f; tz = 0f;
            }
            float sx = (float)((float)(ox + (float)((float)(tx * k_BALL_RADIUS) * CueMaxHitRadius)) - (float)(qx * k_BALL_DIAMETRE));
            float sy = (float)((float)(oy + (float)((float)(ty * k_BALL_RADIUS) * CueMaxHitRadius)) - (float)(qy * k_BALL_DIAMETRE));
            float sz = (float)((float)(oz + (float)((float)(tz * k_BALL_RADIUS) * CueMaxHitRadius)) - (float)(qz * k_BALL_DIAMETRE));
            float[] r = ray;
            r[BasisSphereCastShim.RayOriginX] = sx;
            r[BasisSphereCastShim.RayOriginY] = sy;
            r[BasisSphereCastShim.RayOriginZ] = sz;
            r[BasisSphereCastShim.RayDirectionX] = qx;
            r[BasisSphereCastShim.RayDirectionY] = qy;
            r[BasisSphereCastShim.RayDirectionZ] = qz;
            if (BasisSphereCastShim.RaySphere(r, ox, oy, oz, k_BALL_RADIUS_SQRPE))
            {
                cueHitX = r[BasisSphereCastShim.RayHitX]; cueHitY = r[BasisSphereCastShim.RayHitY]; cueHitZ = r[BasisSphereCastShim.RayHitZ];
            }
            Qx = cueHitX; Qy = cueHitY; Qz = cueHitZ;
        }
        cueQX = Qx; cueQY = Qy; cueQZ = Qz;

        cueA = (float)((float)((float)(nx * Qx) + (float)(ny * Qy)) + (float)(nz * Qz)) + planeDistance;
        cueB = Qy - oy;
        cueC = Mathf.Sqrt((float)((float)(k_BALL_RADIUS * k_BALL_RADIUS) - (float)(cueA * cueA)) - (float)(cueB * cueB));

        float adj = Mathf.Sqrt((float)(qx * qx) + (float)(qz * qz));
        float opp = qy;
        cueTheta = -Mathf.Atan(opp / adj);

        cueCos = Mathf.Cos(cueTheta);
        cueSin = Mathf.Sin(cueTheta);
    }

    public void _ApplyPhysics()
    {
        applyPhysics(inV0);
    }

    private void applyPhysics(float V0)
    {
        GameObject cuetip = table.activeCue._GetCuetip();

        Vector3 q = table_Surface.InverseTransformDirection(cuetip.transform.forward);
        Vector3 o = table.ballsP[0];
        Vector3 up = table_Surface.up;
        solveCueContact(q.x, q.y, q.z, o.x, o.y, o.z, up.x, up.y, up.z);
        float a = cueA, b = cueB, c = cueC, theta = cueTheta, cosTheta = cueCos, sinTheta = cueSin;

        float k_CUE_MASS = 0.5f;
        float F = (float)((float)((float)(2 * k_BALL_MASS) * V0) / (float)((float)(1 + (float)(k_BALL_MASS / k_CUE_MASS)) + (float)((float)(5 / (float)(2 * k_BALL_RADIUS)) * (float)((float)((float)((float)(a * a) + (float)((float)(b * b) * (float)(cosTheta * cosTheta))) + (float)((float)(c * c) * (float)(sinTheta * sinTheta))) - (float)((float)((float)((float)(2 * b) * c) * cosTheta) * sinTheta)))));
        table._LogWarn("cue ball was hit at (" + a.ToString("F2") + "," + b.ToString("F2") + "," + c.ToString("F2") + ") with angle " + (float)(theta * Mathf.Rad2Deg) + " and initial velocity " + V0.ToString("F2") + "m/s");

        float I = (float)((float)(2f / 5f * k_BALL_MASS) * (float)(k_BALL_RADIUS * k_BALL_RADIUS));
        float velY = (float)((float)(-F / k_BALL_MASS) * cosTheta);
        float velZ = (float)((float)(-F / k_BALL_MASS) * sinTheta);
        float invI = (float)(1 / I);
        float spinX = (float)((float)((float)((float)(-c * F) * sinTheta) + (float)((float)(b * F) * cosTheta)) * invI);
        float spinY = (float)((float)((float)(a * F) * sinTheta) * invI);
        float spinZ = (float)((float)((float)(-a * F) * cosTheta) * invI);

        spinX = -spinX;
        table._LogWarn("initial cue ball velocities are v=" + new Vector3(0, velY, velZ) + ", w=" + new Vector3(spinX, spinY, spinZ));

        float m_e = 0.02f;

        float aOverR = (float)(a / k_BALL_RADIUS);
        float alpha = (float)((float)(-Mathf.Atan(
            (float)((float)((float)(5f / 2f * a) / k_BALL_RADIUS) * Mathf.Sqrt(1f - (float)(aOverR * aOverR))) /
            (float)((float)(1 + (float)(k_BALL_MASS / m_e)) + (float)(5f / 2f * (float)(1f - (float)(aOverR * aOverR))))
        ) * 180) / Mathf.PI);

        float rvy = velZ;
        if (rvy > 0)
        {
            rvy = 0;
            table._Log("prevented scooping");
        }

        fromBack(cueJX, cueJY, cueJZ);
        float rX = rqx, rY = rqy, rZ = rqz, rW = rqw;
        rotate(rX, rY, rZ, rW, spinX, -spinZ, spinY);
        Vector3 w = new Vector3(qrx, qry, qrz);
        rotate(rX, rY, rZ, rW, -0f, rvy, -velY);
        angleAxis(alpha, up.x, up.y, up.z);
        rotate(rqx, rqy, rqz, rqw, qrx, qry, qrz);

        table.ballsV[0] = new Vector3(qrx, qry, qrz);
        table.ballsW[0] = w;
    }
}
