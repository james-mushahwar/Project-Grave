using System.Collections;
using System.Collections.Generic;
using System;
using _Scripts.Gameplay.Architecture.Managers;
using Cinemachine;
using UnityEngine;
using _Scripts.Gameplay.General.Morgue.Bodies;
using _Scripts.Gameplay.General.Identification;
using _Scripts.Gameplay.Audio;
using _Scripts.Gameplay.VFX;
using JetBrains.Annotations;
using _Scripts.Gameplay.Animate.Rig;

[Serializable]
public class StringStringDictionary : SerializableDictionary<string, string> {}

[Serializable]
public class ObjectColorDictionary : SerializableDictionary<UnityEngine.Object, Color> {}

[Serializable]
public class ColorArrayStorage : SerializableDictionary.Storage<Color[]> {}

[Serializable]
public class StringColorArrayDictionary : SerializableDictionary<string, Color[], ColorArrayStorage> {}

[Serializable]
public class MyClass
{
    public int i;
    public string str;
}

[Serializable]
public class QuaternionMyClassDictionary : SerializableDictionary<Quaternion, MyClass> {}

//Project Grave Dictionaries 
[Serializable]
public class MorgueAnimTypeAnimationDictionary : SerializableDictionary<EMorgueAnimType, Animation> {}
[Serializable]
public class MorgueAnimTypeNameDictionary : SerializableDictionary<EMorgueAnimType, string> {}

// Optional: Attribute to make Hash field read-only in inspector
public class ReadOnlyAttribute : PropertyAttribute { }


[Serializable]
public class VirtualCameraTypeDictionary : SerializableDictionary<EVirtualCameraType, CinemachineVirtualCamera> { }
[Serializable]
public class RuntimeIDVirtualCameraDictionary : SerializableDictionary<RuntimeID, SerializableDictionary<EVirtualCameraType, CinemachineVirtualCamera>> { }

[Serializable]
public class HumanMorgueBodyVariantDictionary : SerializableDictionary<EMorgueBodyVariant, HumanMorgueBodyVariant> { }

//Audio
[Serializable]
public class AudioCueDictionary : SerializableDictionary<EAudioCue, AudioCueScriptableObject> { }

//Particle
[Serializable]
public class ParticleGroupDictionary : SerializableDictionary<EParticleGroup, ParticleGroupScriptableObject> { }

//Animation
[Serializable]
public class RigIKTypeDictionary : SerializableDictionary<ERigBehaviourType, MonoBehaviour> { }

//Collectibles
[Serializable]
public class CollectibleItemGODictionary : SerializableDictionary<ECollectibleItem, GameObject> { }
