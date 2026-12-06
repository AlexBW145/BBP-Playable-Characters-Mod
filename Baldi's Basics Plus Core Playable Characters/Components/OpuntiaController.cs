using HarmonyLib;
using MTM101BaldAPI;
using MTM101BaldAPI.Components;
using MTM101BaldAPI.PlusExtensions;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BBP_Playables.Core;

[RequireComponent(typeof(PlayerManager), typeof(PlayerMovement))]
public class OpuntiaController : PlayableCharacterComponent, IEntityTrigger
{
    internal static ParticleSystem spikeBurstPre, bloomingPre;
    internal static SoundObject spikeBurstSnd, bloomSnd, bounceSnd;
    internal static SoundObject[] landSnds;
    private MovementModifier moveMod = new(Vector3.zero, 0f)
    {
        priority = 0,
        ignoreAirborne = true,
        frictionForce = true,
    };
    private ValueModifier bloomMod = new ValueModifier(1.5f, 0f);
    private Vector2 _absoluteVector, _deltaVector;
    private Vector3 _moveX, _moveZ, bounceVector;
    private bool blooming, bounceBack;
    private bool spoopMode { get; set; }
    private bool isPokeyTime => pokey <= 0f;
    private float pokey = 30f, photosynthesis = InitialPhotosynthTime;
    private float minimumPhotosynthLevel = 0.75f, photosynthLevelPower = 0.5f, bounceElasped = 0f;
    private const float InitialPhotosynthTime = 99f;
    private float InitialPhotosynthTimeWithSticker => InitialPhotosynthTime + (InitialPhotosynthTime * StickerManager.Instance.StickerValue(storage));
    private ParticleSystem spikeBurst, bloomParticles;
    internal static PropagatedAudioManager audManPre;
    private AudioManager audMan;

    private readonly Sticker
        storage = EnumExtensions.GetFromExtendedName<Sticker>("OpuntiaPhotosynthesisBoost");

    public override void Initialize()
    {
        base.Initialize();
        gameObject.SetActive(false);
        audMan = Instantiate(audManPre, transform, false);
        pm.plm.am.moveMods.Add(moveMod);
    }
    public override void SpoopBegin(BaseGameManager manager) => spoopMode = true;
    protected override void Start()
    {
        photosynthesis = InitialPhotosynthTimeWithSticker;
        base.Start();
        spikeBurst = Instantiate(spikeBurstPre, transform, false);
        bloomParticles = Instantiate(bloomingPre, transform, false);
    }
    void Update()
    {
        if (pokey > 0f)
            pokey -= pm.PlayerTimeScale * Time.deltaTime;
        HandlePhotosynthesis();
        float speed = 1.55f;
        int forward = 1;
        if (pm.reversed)
            forward = -1;
        if (!pm.plm.Entity.InteractionDisabled)
        {
            InputManager.Instance.GetAnalogInput(pm.plm.movementAnalogData, out _absoluteVector, out _deltaVector);
            _moveX = transform.right * _absoluteVector.x * forward;
            _moveZ = transform.forward * _absoluteVector.y;
            moveMod.movementMultiplier = Mathf.MoveTowards(moveMod.movementMultiplier, (_moveX + _moveZ).magnitude, speed * (pm.PlayerTimeScale * Time.deltaTime));
            if (pm.plm.Entity.InternalMovement.magnitude > ((Time.deltaTime * pm.PlayerTimeScale) * ActualMultiplier) || (bounceBack && IsGrounded) || !IsGrounded)
                JumpCam((pm.plm.walkSpeed / 3f) * moveMod.movementMultiplier);
        }
    }

    private static FieldInfo
        _physicalHeight = AccessTools.Field(typeof(Entity), "physicalHeight"),
        _verticalScaleFactor = AccessTools.Field(typeof(Entity), "verticalScaleFactor");
    private static MethodInfo
        _OverriddenHeight = AccessTools.PropertyGetter(typeof(Entity), "OverriddenHeight"),
        _OverriddenHeightWithScaleFactor = AccessTools.PropertyGetter(typeof(Entity), "OverriddenHeightWithScaleFactor");

    private bool IsGrounded => pm.plm.Entity.Flipped ? pm.cameraBase.transform.localPosition.y >= GetScaledPosResized(0f) : pm.cameraBase.transform.localPosition.y <= GetScaledPosResized(0f);
    private float GetScaledPos(float y)
    {
        float
            physicalHeight = (float)_physicalHeight.GetValue(null),
            OverriddenHeight = (float)_OverriddenHeight.Invoke(pm.plm.Entity, null),
            verticalScaleFactor = (float)_verticalScaleFactor.GetValue(pm.plm.Entity),
            OverriddenHeightWithScaleFactor = (float)_OverriddenHeightWithScaleFactor.Invoke(pm.plm.Entity, null);
        if (pm.plm.Entity.Grounded)
        {
            if (!pm.plm.Entity.Flipped)
                return y - physicalHeight + OverriddenHeight * verticalScaleFactor;
            else
                return y - physicalHeight + OverriddenHeightWithScaleFactor;
        }
        else
            return y - physicalHeight + OverriddenHeight;
    }
    private float GetScaledPosResized(float y) // Stupid component is not great with resized player.
    {
        y = GetScaledPos(y);
        if (pm.transform.localScale != Vector3.one)
            return GetResizedValue(y);
        return y;
    }
    private float GetResizedValue(float y)
    {
        float scale = pm.transform.localScale.y, result = 0f;
        if (scale < 1f)
            result = (0f - (5f / (scale * 2f)));
        else if (scale > 1f)
            result = (5f / (scale * 2f));
        if (pm.plm.Entity.Flipped)
        {
            if (scale < 1f)
                return y += (result + 10f);
            else if (scale > 1f)
                return y += (0f - result);
        }
        return y += result;
    }
    private void JumpCam(float speed)
    {
        float jumpy = pm.plm.walkSpeed * 0.01f;  //0.5f; //- ((bounceElasped / 2.5f) * 1.5f);
        var cam = pm.cameraBase;
        /*if (bounceBack)
            bounceElasped += (Physics.gravity.y * Mathf.Max((2.5f - bounceElasped) / 2.5f, Time.deltaTime * 2.5f)) * (pm.PlayerTimeScale * Time.deltaTime);
        else
            bounceElasped += Mathf.Sqrt(jumpy * -2.0f * Physics.gravity.y) * (pm.PlayerTimeScale * Time.deltaTime);*/
        if (bounceBack)
            bounceElasped += Physics.gravity.y * (pm.PlayerTimeScale * Time.deltaTime); // gravity y is a negative value
        else
            bounceElasped = Mathf.Sqrt(jumpy * -2.0f * Physics.gravity.y);
        //bounceElasped = Mathf.MoveTowards(bounceElasped, bounceBack ? 0f : 2.5f, 5.55f * (pm.PlayerTimeScale * Time.deltaTime));
        bounceVector = cam.transform.localPosition;
        bounceVector.y += (pm.plm.Entity.Flipped ? -1f : 1f) * bounceElasped * (2f * (pm.PlayerTimeScale * Time.deltaTime));
        if (!bounceBack && (pm.plm.Entity.Flipped ? bounceVector.y < GetScaledPosResized(0f) : bounceVector.y > GetScaledPosResized(0f)))
        {
            if (IsGrounded)
            {
                moveMod.movementAddend = (_moveX + _moveZ).normalized * speed;
                audMan.PlaySingle(bounceSnd);
            }
            if (pm.plm.Entity.Flipped ? bounceVector.y <= GetScaledPosResized(-0.5f) : bounceVector.y >= GetScaledPosResized(0.5f))
                bounceBack = true;
        }
        else if (bounceBack && IsGrounded)
        {
            moveMod.movementAddend = Vector3.zero;
            bounceBack = false;
            bounceElasped = 0f;
            bounceVector.y = GetScaledPosResized(0f);
            audMan.PlayRandomAudio(landSnds);
        }
        cam.transform.localPosition = bounceVector;
    }

    private void HandlePhotosynthesis()
    {
        float lightPower = pm.ec.LightLevel(transform.position);
        float photoPower = photosynthLevelPower;
        if (pm?.plm?.Entity?.CurrentRoom?.functionObject != null && pm?.plm?.Entity?.CurrentRoom?.functionObject?.GetComponent<SunlightRoomFunction>() != null)
            photoPower *= 2f;
        if (pm.ec.Active && spoopMode && lightPower > minimumPhotosynthLevel)
            photosynthesis -= (!blooming ? (lightPower * photoPower) : 1f) * (pm.PlayerTimeScale * Time.deltaTime);
        if (photosynthesis <= 0f)
        {
            blooming = !blooming;
            var statmod = pm.GetMovementStatModifier();
            if (blooming)
            {
                statmod.AddModifier("walkSpeed", bloomMod);
                statmod.AddModifier("runSpeed", bloomMod);
                statmod.AddModifier("staminaDrop", bloomMod);
                statmod.AddModifier("staminaMax", bloomMod);
                bloomParticles.Play();
            }
            else
            {
                statmod.RemoveModifier(bloomMod);
                pm.plm.stamina /= bloomMod.multiplier;
                bloomParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            photosynthesis = InitialPhotosynthTimeWithSticker;
            audMan.PlaySingle(bloomSnd);
        }
    }

    public void EntityTriggerEnter(Entity otherEntity, Collider other, bool validCollision)
    {
        if (other.CompareTag("NPC") && isPokeyTime && validCollision)
            StartCoroutine(pm.ec.DelayMethod(Poke, 0.01f, otherEntity));
    }

    private float ActualMultiplier
    {
        get
        {
            var am = pm.plm.am;
            if (am.Multiplier == 1f)
                return 1f;

            float num = 1f;
            foreach (MovementModifier moveMod in am.moveMods)
            {
                if (moveMod == this.moveMod) continue;
                if (((!moveMod.ignoreGrounded && pm.plm.Entity.Grounded) || (!moveMod.ignoreAirborne && !pm.plm.Entity.Grounded)) && ((!am.ignoreFrictionForce && moveMod.frictionForce) || (!am.ignoreNonFrictionForce && !moveMod.frictionForce)))
                    num *= moveMod.movementMultiplier;
            }

            return num;
        }
    }
    private void Poke(Entity entity)
    {
        if (ActualMultiplier != 0f) return;
        entity.AddForce(new Force((entity.transform.position - transform.position).normalized, 5f, -0.5f));
        foreach (var npcentity in Entity.allEntities.Where(x => x.gameObject.CompareTag("NPC")))
        {
            if (!(Vector3.Distance(npcentity.transform.position, transform.position) < 30f || npcentity == entity)) continue;
            npcentity.GetComponent<Looker>()?.Blink();
            npcentity.GetComponent<NPC>().PlayerLost(pm);
            npcentity.GetComponent<NPC>().behaviorStateMachine.CurrentState.PlayerLost(pm);
            npcentity.AddForce(new Force((npcentity.transform.position - transform.position).normalized, 5f, -5f));
        }
        spikeBurst.Play();
        audMan.PlaySingle(spikeBurstSnd);
        pokey = UnityEngine.Random.Range(60f, 90f);
    }

    public void EntityTriggerStay(Entity otherEntity, Collider other, bool validCollision)
    {
    }

    public void EntityTriggerExit(Entity otherEntity, Collider other, bool validCollision)
    {
    }
}