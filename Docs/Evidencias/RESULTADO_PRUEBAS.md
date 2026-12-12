# Resultado de las pruebas automáticas — NitroRhythm

Generado: 2026-12-12 · Unity 6000.5.8f1 · Unity Test Framework 1.7.0

> Archivo generado por `Docs/Tools/docs/summarize_tests.py` a partir de
> `Logs/test_results_*.xml`. Las pruebas "Omitida" son generadores de capturas que
> solo corren con la variable `NITRO_SHOT_DIR` definida.

## PlayMode

Total 93 · aprobadas 75 · fallidas 0 · omitidas 18

| Clase | Prueba | Resultado | Duración (s) |
| :-- | :-- | :-- | :-- |
| AnimationAndAmbienceTests | Animator_KeepsKartAndPilotUnderTheRigWithoutShear | OK | 0.14 |
| AnimationAndAmbienceTests | Animator_RollsIntoTurnsAndSquashesOnLanding | OK | 2.38 |
| AnimationAndAmbienceTests | HoverEffect_KeepsTheSelectionColourSetByTheScreen | OK | 0.25 |
| AnimationAndAmbienceTests | Visualizer_BuildsTwoEqualizerWallsThatFollowTheLeader | OK | 0.02 |
| CharacterDisplayAlignmentTests | InRaceKarts_RenderViews | Omitida | 0.01 |
| CharacterDisplayAlignmentTests | PilotIsCenteredOnKart_ForEveryCharacter | OK | 0.03 |
| GameplayEvidenceCapture | CaptureCharacterSelectAndResults | Omitida | 0.00 |
| GameplayEvidenceCapture | CaptureControlsGuides | Omitida | 0.00 |
| GameplayEvidenceCapture | CaptureCooperativeSplitScreen | Omitida | 0.00 |
| GameplayEvidenceCapture | CaptureDomainShowcase | Omitida | 0.00 |
| GameplayEvidenceCapture | CaptureEveryDomain | Omitida | 0.00 |
| GameplayEvidenceCapture | CaptureGameplayHud | Omitida | 0.00 |
| GameplayEvidenceCapture | CaptureInterfaceScreens | Omitida | 0.00 |
| GameplayEvidenceCapture | CaptureKeyArt | Omitida | 0.00 |
| GameplayEvidenceCapture | CaptureLevelIntroCards | Omitida | 0.00 |
| GameplayEvidenceCapture | CaptureRound6AnimationAndTransition | Omitida | 0.00 |
| GameplayEvidenceCapture | CaptureRound7Screens | Omitida | 0.00 |
| GameplayEvidenceCapture | CaptureRound8Juice | Omitida | 0.00 |
| GameplayEvidenceCapture | CaptureRound9 | Omitida | 0.00 |
| GameplayEvidenceCapture | CaptureVillainAttacks | Omitida | 0.00 |
| GameplayFlowTests | CaptureFollowCameraView | Omitida | 0.00 |
| GameplayFlowTests | Cooperative_GoalAdvancesEvenIfThePartnerStaysBehind | OK | 29.99 |
| GameplayFlowTests | Cooperative_PlayersShowTheirOwnDistinctKartsAndCameras | OK | 4.85 |
| GameplayFlowTests | FirstLevel_ShowsTheControlsGuide_AndRunsOnceClosed | OK | 9.63 |
| GameplayFlowTests | KnockedOutKart_WaitsFiveSecondsThenRevivesAtCheckpoint | OK | 13.86 |
| GameplayFlowTests | PlayerTwo_IsNeverTheSamePilotAsPlayerOne | OK | 0.00 |
| GameplayFlowTests | ReachingTheGoal_AdvancesToTheNextLevel | OK | 23.49 |
| GameplayFlowTests | RealScene_KartDrivesAndCameraFollowsIt | OK | 10.86 |
| HudAndFeedbackTests | Bot_JumpsOverTrackGaps | OK | 6.03 |
| HudAndFeedbackTests | CameraFollow_ShakeReturnsToRest | OK | 0.41 |
| HudAndFeedbackTests | Checkpoint_RaisesEventAndMovesForwardOnly | OK | 0.01 |
| HudAndFeedbackTests | Hud_ComputeRank_CountsOpponentsAhead | OK | 0.00 |
| HudAndFeedbackTests | Hud_FormatTime_UsesMinutesSecondsCentiseconds | OK | 0.00 |
| HudAndFeedbackTests | Kart_BoostExposesTimeLeft | OK | 0.00 |
| HudAndFeedbackTests | Sfx_ClipsAreSynthesizedAndAudible | OK | 0.00 |
| HudAndFeedbackTests | Track_EveryDomainStartsWithASafeRunway | OK | 0.00 |
| HudAndFeedbackTests | Track_FirstDomainIsGentlerThanTheLast | OK | 0.00 |
| HudAndFeedbackTests | VillainHit_RaisesHitEventAndExposesSlowTimer | OK | 0.02 |
| LegacyEvidenceCapture | CaptureLegacyBefore | Omitida | 0.00 |
| Phase0Tests | Checkpoints_AreFewAndEvenlySpread | OK | 0.00 |
| Phase0Tests | Kart_ModelFacesForward_AndPilotSitsBehindCenter | OK | 0.05 |
| Phase0Tests | Villain_EveryAttackKindRunsWithoutErrors | OK | 3.22 |
| Phase0Tests | Villain_StaysInRangeAndAttacksTheLeadPlayer | OK | 14.02 |
| Phase1Tests | GameSession_RestartRewindsTotalsToTheLevelStart | OK | 0.00 |
| Phase1Tests | GameSession_RunAdvancesThroughAllPlayableDomains | OK | 0.00 |
| Phase1Tests | LevelManager_BuildsOnlyTheRequestedDomain | OK | 0.09 |
| Phase2Tests | Decorator_KeepsEveryPropClearOfTheTrack | OK | 0.49 |
| Phase2Tests | EveryDomain_HasAnAudibleAmbience | OK | 0.19 |
| Phase2Tests | EveryDomain_HasItsOwnMusicThatTheAnalyserUnderstands | OK | 1.76 |
| Phase2Tests | EveryPlayableDomain_HasAThemeWithPropsAndDistinctLook | OK | 0.00 |
| Phase2Tests | Fonts_OrbitronRajdhaniAndIconsAreAvailable | OK | 0.00 |
| Phase2Tests | Hud_BuildsAndUpdatesWithoutErrors | OK | 0.05 |
| Phase2Tests | Results_RankThresholds | OK | 0.00 |
| Phase2Tests | UiFactory_BuildsNeonControls | OK | 0.06 |
| PrototypePlayModeTests | AudioAnalysis_DetectsTempoAndBeats | OK | 0.08 |
| PrototypePlayModeTests | BadReward_TravelsParabola_ThenExplodesAtTarget | OK | 1.25 |
| PrototypePlayModeTests | GameSession_StoresCharacterSelection | OK | 0.01 |
| PrototypePlayModeTests | InputProviders_AreDecoupledFromPhysics | OK | 0.00 |
| PrototypePlayModeTests | Kart_AcceleratesForward_WithScriptedInput | OK | 1.80 |
| PrototypePlayModeTests | Kart_JumpsWhenGrounded | OK | 0.72 |
| PrototypePlayModeTests | LevelManager_GeneratesSevenAudioReactiveDomains | OK | 0.44 |
| PrototypePlayModeTests | PrototypeData_LoadsTenDomainsAndThreeCharacters | OK | 0.00 |
| PrototypePlayModeTests | ReactiveTrack_MapsBassToGapsAndTrebleToObstacles | OK | 0.00 |
| PrototypePlayModeTests | VillainBoss_DrivesForward | OK | 1.01 |
| Round6Tests | LevelTransition_PlaysAndThenContinues | OK | 5.48 |
| Round6Tests | Pilot_HasSkeletalClipsAndSteersWithTheKart | OK | 0.63 |
| Round6Tests | RiggedKart_HasFourWheelsThatSpinWhenDriving | OK | 0.42 |
| Round6Tests | Track_LevelLastsAsLongAsItsMusicAtCruiseSpeed | OK | 0.00 |
| Round6Tests | Track_PlatformEdgesFallOnTheBeats | OK | 0.00 |
| Round7Tests | BootSplash_EndsOnItsOwn | OK | 4.10 |
| Round7Tests | Credits_OpenAndClose | OK | 0.51 |
| Round7Tests | DemoInvulnerability_IgnoresTheVillainHits | OK | 0.00 |
| Round7Tests | RaceCountdown_FreezesThenStartsOnGo | OK | 2.37 |
| Round7Tests | StoryEnding_StartedRightAfterAnotherStoryStaysPlaying | OK | 35.29 |
| Round7Tests | StoryIntro_PlaysEveryPanelAndThenContinues | OK | 32.94 |
| Round9Tests | BeatSpikes_RiseAndFallWithTheBeat | OK | 2.54 |
| Round9Tests | HopRun_BotHopsAcrossTheTilesOnTheBeat | OK | 5.15 |
| Round9Tests | Judge_GradesByDistanceToTheBeat | OK | 0.00 |
| Round9Tests | Kart_CanDoubleJumpOnceInTheAir | OK | 0.83 |
| Round9Tests | Kart_GlidesWhileHoldingJump | OK | 2.40 |
| Round9Tests | Track_EveryDomainHasItsOwnRhythmSectionsOnTheBeatGrid | OK | 0.01 |
| TrailerRecorder | RecordTrailerFootage | Omitida | 0.00 |
| UserSongTests | Analysis_FindsTheTempoOfRawSamples | OK | 0.02 |
| UserSongTests | CleanName_DropsExtensionAndUnderscores | OK | 0.00 |
| UserSongTests | Loader_ReadsALocalWavFile | OK | 0.10 |
| UserSongTests | Loader_ReadsAnMp3File | OK | 0.05 |
| UserSongTests | Loader_ReportsAMissingFile | OK | 0.00 |
| UserSongTests | MusicController_PlaysTheDomainSectionOfTheUserSong | OK | 0.17 |
| UserSongTests | SectionAnalysis_KeepsTempoAndBuildsATrack | OK | 0.15 |
| UserSongTests | SectionClip_HasTheSectionLengthAndFadedEdges | OK | 0.10 |
| UserSongTests | Sections_OfAShortSongOverlapButKeepAPlayableLength | OK | 0.06 |
| UserSongTests | Sections_SplitALongSongInOrderFromStartToEnd | OK | 0.22 |
| UserSongTests | ToMono_AveragesChannelsAndCapsTheLength | OK | 0.00 |

## EditMode

Total 4 · aprobadas 4 · fallidas 0 · omitidas 0

| Clase | Prueba | Resultado | Duración (s) |
| :-- | :-- | :-- | :-- |
| SceneSetupTests | BlenderModelsAreImported | OK | 0.04 |
| SceneSetupTests | FourPrototypeScenesExist | OK | 0.01 |
| SceneSetupTests | NarrativeDatabaseIsImported | OK | 0.01 |
| SceneSetupTests | ScenesAreRegisteredInBuildSettings | OK | 0.00 |

## Resumen global

**79 aprobadas, 0 fallidas, 18 omitidas de 97.** Línea base anterior a esta ronda de ajustes: 14 pruebas.

### Cómo reproducirlo

```bash
UNITY=/home/jenifrutica/SENA/Unity/Hub/Editor/6000.5.8f1/Editor/Unity
flatpak run --command="$UNITY" com.unity.UnityHub -batchmode -nographics \
  -projectPath "$PWD" -runTests -testPlatform PlayMode -testResults Logs/test_results_playmode.xml
flatpak run --command="$UNITY" com.unity.UnityHub -batchmode -nographics \
  -projectPath "$PWD" -runTests -testPlatform EditMode -testResults Logs/test_results_editmode.xml
```
