# Pruebas

## Alcance y evidencia

Revisión del 29 de diciembre de 2026 sobre `feature/chat-integration` (base `ec8ce91` y cambios locales de participación de invitados y pruebas). Se aprobaron 471 casos unitarios en memoria, 442 del servidor y 29 del cliente. Cada combinación de argumentos tiene una ficha. La referencia funcional ubica la regla comprobada y no acredita por sí sola el caso de uso completo.

La numeración corresponde a esta revisión. Para comparar versiones se usan la clase y el caso ejecutable con sus argumentos. Cada evidencia identifica el archivo TRX, el testId y la duración. Los archivos se conservan fuera del repositorio en `RevisionInvitados29`, junto a la carpeta del repositorio.

| Referencia funcional | Casos aprobados |
| --- | ---: |
| Acceso y cuenta | 36 |
| CU-21 y Anexo A | 277 |
| CU-17 a CU-21 | 21 |
| CU-01, CU-02 y CU-04 | 20 |
| HU-CU-24 | 12 |
| CU-06 y CU-07 | 33 |
| CU-05 y CU-27 | 38 |
| Cliente transversal | 3 |
| CU-22 | 8 |
| CU-19 | 3 |
| HU-CU-23 | 20 |

## Casos unitarios

### PU-001. Evaluar banderas persistidas de acceso

- **Clase:** `DominoAllFives.Server.Tests.AccountAccessStatusTests`.
- **Caso ejecutable:** `EnsureCanLogin_StoredFlags_ReturnsExpectedStatus(False,False,None)`.
- **Origen:** [AccountAccessStatusTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/AccountAccessStatusTests.cs#L14).
- **Datos:** `isDeleted=False; isBanned=False; expectedStatus=None`
- **Precondiciones:** isDeleted=False; isBanned=False.
- **Postcondiciones:** Estado de acceso calculado.
- **Resultado esperado:** LoginStatus.None.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f5738a6b-ccf9-6258-8383-8a386f835c1f`, duración `00:00:00.0000001`.

### PU-002. Evaluar banderas persistidas de acceso

- **Clase:** `DominoAllFives.Server.Tests.AccountAccessStatusTests`.
- **Caso ejecutable:** `EnsureCanLogin_StoredFlags_ReturnsExpectedStatus(False,True,Banned)`.
- **Origen:** [AccountAccessStatusTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/AccountAccessStatusTests.cs#L14).
- **Datos:** `isDeleted=False; isBanned=True; expectedStatus=Banned`
- **Precondiciones:** isDeleted=False; isBanned=True.
- **Postcondiciones:** Estado de acceso calculado.
- **Resultado esperado:** LoginStatus.Banned.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `1dea2253-0a9c-c604-5a8b-f94f95680669`, duración `00:00:00.0000001`.

### PU-003. Evaluar banderas persistidas de acceso

- **Clase:** `DominoAllFives.Server.Tests.AccountAccessStatusTests`.
- **Caso ejecutable:** `EnsureCanLogin_StoredFlags_ReturnsExpectedStatus(True,True,InvalidCredentials)`.
- **Origen:** [AccountAccessStatusTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/AccountAccessStatusTests.cs#L14).
- **Datos:** `isDeleted=True; isBanned=True; expectedStatus=InvalidCredentials`
- **Precondiciones:** isDeleted=True; isBanned=True.
- **Postcondiciones:** Estado de acceso calculado.
- **Resultado esperado:** LoginStatus.InvalidCredentials.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `687de446-fa41-d19d-20bb-fdd2dd2c16a5`, duración `00:00:00.0130000`.

### PU-004. Conservar código de rechazo de negocio

- **Clase:** `DominoAllFives.Server.Tests.AccountRuleExceptionTests`.
- **Caso ejecutable:** `Constructor_DefinedIssue_PreservesIssue(Banned)`.
- **Origen:** [AccountRuleExceptionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/AccountRuleExceptionTests.cs#L13).
- **Datos:** `issue=Banned`
- **Precondiciones:** Valor definido del enum de la excepción: Banned.
- **Postcondiciones:** Excepción construida con Issue inmutable.
- **Resultado esperado:** Issue igual a Banned.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a556ccc1-73ee-1d6f-ec67-54d5cdd9a9d5`, duración `00:00:00.0000001`.

### PU-005. Conservar código de rechazo de negocio

- **Clase:** `DominoAllFives.Server.Tests.AccountRuleExceptionTests`.
- **Caso ejecutable:** `Constructor_DefinedIssue_PreservesIssue(InvalidCredentials)`.
- **Origen:** [AccountRuleExceptionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/AccountRuleExceptionTests.cs#L13).
- **Datos:** `issue=InvalidCredentials`
- **Precondiciones:** Valor definido del enum de la excepción: InvalidCredentials.
- **Postcondiciones:** Excepción construida con Issue inmutable.
- **Resultado esperado:** Issue igual a InvalidCredentials.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8f7068a4-c255-37ce-3ca5-a648dabcc0fb`, duración `00:00:00.0010000`.

### PU-006. Rechazar código de negocio indefinido

- **Clase:** `DominoAllFives.Server.Tests.AccountRuleExceptionTests`.
- **Caso ejecutable:** `Constructor_UndefinedIssue_ThrowsArgumentOutOfRangeException`.
- **Origen:** [AccountRuleExceptionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/AccountRuleExceptionTests.cs#L24).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Enum convertido desde int.MaxValue.
- **Postcondiciones:** No se construye una excepción de negocio válida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ea40ebaa-7a67-890a-ba39-f756f953cc75`, duración `00:00:00.0030000`.

### PU-007. Rechazar credenciales sin contraseña

- **Clase:** `DominoAllFives.Server.Tests.AuthenticationControllerTests`.
- **Caso ejecutable:** `LoginWithAccount_MissingPassword_ThrowsInvalidCredentials`.
- **Origen:** [AuthenticationControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/AuthenticationControllerTests.cs#L27).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** AuthenticationController; identificador de prueba válido y contraseña null.
- **Postcondiciones:** No se inicia autenticación persistida.
- **Resultado esperado:** AccountRuleException con Issue=InvalidCredentials.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `56d8d64d-f630-ef20-98e0-380d7ee774b3`, duración `00:00:00.2390000`.

### PU-008. Rechazar credenciales nulas

- **Clase:** `DominoAllFives.Server.Tests.AuthenticationControllerTests`.
- **Caso ejecutable:** `LoginWithAccount_NullCredentials_ThrowsInvalidCredentials`.
- **Origen:** [AuthenticationControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/AuthenticationControllerTests.cs#L13).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** AuthenticationController; argumento Credentials null.
- **Postcondiciones:** No se inicia autenticación persistida.
- **Resultado esperado:** AccountRuleException con Issue=InvalidCredentials.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `fe0d8850-a185-4807-71a4-b6f99995d90f`, duración `00:00:00.0010000`.

### PU-009. Normalizar identificador de login

- **Clase:** `DominoAllFives.Server.Tests.CredentialsTests`.
- **Caso ejecutable:** `ForLogin_PaddedIdentifier_TrimsIdentifier`.
- **Origen:** [CredentialsTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/CredentialsTests.cs#L11).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Identificador de prueba con dos espacios a cada lado.
- **Postcondiciones:** Credencial creada.
- **Resultado esperado:** EmailOrUsername igual a player.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `d797f677-68cc-528b-b847-2a66a834e749`, duración `00:00:00.0000001`.

### PU-010. Conservar espacios de contraseña

- **Clase:** `DominoAllFives.Server.Tests.CredentialsTests`.
- **Caso ejecutable:** `ForLogin_PaddedPassword_PreservesPassword`.
- **Origen:** [CredentialsTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/CredentialsTests.cs#L22).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Contraseña ficticia con dos espacios a cada lado.
- **Postcondiciones:** Credencial creada sin recortar contraseña.
- **Resultado esperado:** Password idéntico al argumento de entrada.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `97c2d141-717a-0013-95c0-e702fa8737b3`, duración `00:00:00.0020000`.

### PU-011. Validar credencial completa

- **Clase:** `DominoAllFives.Server.Tests.CredentialsTests`.
- **Caso ejecutable:** `Validate_CompleteCredentials_ReturnsNone`.
- **Origen:** [CredentialsTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/CredentialsTests.cs#L33).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Identificador y contraseña ficticios no vacíos.
- **Postcondiciones:** Credencial evaluada.
- **Resultado esperado:** LoginStatus.None.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `eef16a6b-7570-ed95-1f84-21b89962318d`, duración `00:00:00.0000001`.

### PU-012. Rechazar credencial incompleta

- **Clase:** `DominoAllFives.Server.Tests.CredentialsTests`.
- **Caso ejecutable:** `Validate_IncompleteCredentials_ReturnsInvalidCredentials("   ","secret")`.
- **Origen:** [CredentialsTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/CredentialsTests.cs#L49).
- **Datos:** `identifier="   "; password="secret"`
- **Precondiciones:** identifier="   "; password="secret"; valores exclusivamente de prueba.
- **Postcondiciones:** Credencial evaluada sin autenticar.
- **Resultado esperado:** LoginStatus.InvalidCredentials.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `2c1b8437-2b40-fa0d-08a8-121819b12d90`, duración `00:00:00.0000001`.

### PU-013. Rechazar credencial incompleta

- **Clase:** `DominoAllFives.Server.Tests.CredentialsTests`.
- **Caso ejecutable:** `Validate_IncompleteCredentials_ReturnsInvalidCredentials("","secret")`.
- **Origen:** [CredentialsTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/CredentialsTests.cs#L49).
- **Datos:** `identifier=""; password="secret"`
- **Precondiciones:** identifier=""; password="secret"; valores exclusivamente de prueba.
- **Postcondiciones:** Credencial evaluada sin autenticar.
- **Resultado esperado:** LoginStatus.InvalidCredentials.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `5b76ba36-063e-97d2-600d-5bb9f128e0cd`, duración `00:00:00.0000001`.

### PU-014. Rechazar credencial incompleta

- **Clase:** `DominoAllFives.Server.Tests.CredentialsTests`.
- **Caso ejecutable:** `Validate_IncompleteCredentials_ReturnsInvalidCredentials("player","   ")`.
- **Origen:** [CredentialsTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/CredentialsTests.cs#L49).
- **Datos:** `identifier="player"; password="   "`
- **Precondiciones:** identifier="player"; password="   "; valores exclusivamente de prueba.
- **Postcondiciones:** Credencial evaluada sin autenticar.
- **Resultado esperado:** LoginStatus.InvalidCredentials.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `e3483ce9-6785-3362-a0f5-8989990b1ed4`, duración `00:00:00.0000001`.

### PU-015. Rechazar credencial incompleta

- **Clase:** `DominoAllFives.Server.Tests.CredentialsTests`.
- **Caso ejecutable:** `Validate_IncompleteCredentials_ReturnsInvalidCredentials("player","")`.
- **Origen:** [CredentialsTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/CredentialsTests.cs#L49).
- **Datos:** `identifier="player"; password=""`
- **Precondiciones:** identifier="player"; password=""; valores exclusivamente de prueba.
- **Postcondiciones:** Credencial evaluada sin autenticar.
- **Resultado esperado:** LoginStatus.InvalidCredentials.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `d74d0a2e-1e0c-fedb-ec5d-47731cdfd37f`, duración `00:00:00.0000001`.

### PU-016. Rechazar credencial incompleta

- **Clase:** `DominoAllFives.Server.Tests.CredentialsTests`.
- **Caso ejecutable:** `Validate_IncompleteCredentials_ReturnsInvalidCredentials("player",null)`.
- **Origen:** [CredentialsTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/CredentialsTests.cs#L49).
- **Datos:** `identifier="player"; password=null`
- **Precondiciones:** identifier="player"; password=null; valores exclusivamente de prueba.
- **Postcondiciones:** Credencial evaluada sin autenticar.
- **Resultado esperado:** LoginStatus.InvalidCredentials.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `760c29fb-3ed0-0a71-7d31-6ee210082d79`, duración `00:00:00.0000001`.

### PU-017. Rechazar credencial incompleta

- **Clase:** `DominoAllFives.Server.Tests.CredentialsTests`.
- **Caso ejecutable:** `Validate_IncompleteCredentials_ReturnsInvalidCredentials(null,"secret")`.
- **Origen:** [CredentialsTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/CredentialsTests.cs#L49).
- **Datos:** `identifier=null; password="secret"`
- **Precondiciones:** identifier=null; password="secret"; valores exclusivamente de prueba.
- **Postcondiciones:** Credencial evaluada sin autenticar.
- **Resultado esperado:** LoginStatus.InvalidCredentials.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `9d06d0a1-320f-d960-aeee-4d5d1a8d014b`, duración `00:00:00.0000001`.

### PU-018. Rechazar primer valor negativo de ficha

- **Clase:** `DominoAllFives.Server.Tests.Gameplay.TileTests`.
- **Caso ejecutable:** `Constructor_NegativeFirstValue_ThrowsArgumentOutOfRangeException`.
- **Origen:** [TileTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/TileTests.cs#L197).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** ID 1; valores -1 y 5.
- **Postcondiciones:** Ficha no construida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `dfc079ab-2fcd-b1f3-6a66-fb6143a4922f`, duración `00:00:00.0000001`.

### PU-019. Rechazar segundo valor mayor a seis

- **Clase:** `DominoAllFives.Server.Tests.Gameplay.TileTests`.
- **Caso ejecutable:** `Constructor_SecondValueAboveSix_ThrowsArgumentOutOfRangeException`.
- **Origen:** [TileTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/TileTests.cs#L218).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** ID 1; valores 2 y 7.
- **Postcondiciones:** Ficha no construida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `9f3d86ac-ba2d-3f1a-ee7b-14a90283b2d9`, duración `00:00:00.0000001`.

### PU-020. Rechazar poder indefinido

- **Clase:** `DominoAllFives.Server.Tests.Gameplay.TileTests`.
- **Caso ejecutable:** `Constructor_UndefinedSpecialPower_ThrowsArgumentOutOfRangeException`.
- **Origen:** [TileTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/TileTests.cs#L239).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** ID 1; valores 2 y 5; poder convertido desde 99.
- **Postcondiciones:** Ficha no construida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `afc306af-6486-f58b-fa7a-56badfe5967f`, duración `00:00:00.0000001`.

### PU-021. Rechazar ID cero de ficha

- **Clase:** `DominoAllFives.Server.Tests.Gameplay.TileTests`.
- **Caso ejecutable:** `Constructor_ZeroIdentifier_ThrowsArgumentOutOfRangeException`.
- **Origen:** [TileTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/TileTests.cs#L176).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** ID 0; valores 2 y 5.
- **Postcondiciones:** Ficha no construida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `d67eba8e-c64d-0664-e4bc-36a32a7c25b9`, duración `00:00:00.0000001`.

### PU-022. Consultar valor opuesto al primero

- **Clase:** `DominoAllFives.Server.Tests.Gameplay.TileTests`.
- **Caso ejecutable:** `GetOtherValue_FirstValue_ReturnsSecondValue`.
- **Origen:** [TileTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/TileTests.cs#L129).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Ficha 2-5; consulta 2.
- **Postcondiciones:** Ficha conservada.
- **Resultado esperado:** 5.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `41a68114-7dc9-314a-5382-6ee2b277b557`, duración `00:00:00.0010000`.

### PU-023. Consultar valor opuesto al segundo

- **Clase:** `DominoAllFives.Server.Tests.Gameplay.TileTests`.
- **Caso ejecutable:** `GetOtherValue_SecondValue_ReturnsFirstValue`.
- **Origen:** [TileTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/TileTests.cs#L142).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Ficha 2-5; consulta 5.
- **Postcondiciones:** Ficha conservada.
- **Resultado esperado:** 2.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `b66b43dc-5f96-46bf-6160-65b2939aa482`, duración `00:00:00.0000001`.

### PU-024. Rechazar valor ausente en ficha

- **Clase:** `DominoAllFives.Server.Tests.Gameplay.TileTests`.
- **Caso ejecutable:** `GetOtherValue_ValueNotOnTile_ThrowsMatchRuleException`.
- **Origen:** [TileTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/TileTests.cs#L155).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Ficha 2-5; consulta 4.
- **Postcondiciones:** Ficha conservada.
- **Resultado esperado:** MatchRuleException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `628df337-8e95-6f5e-d72e-abb4f95b3806`, duración `00:00:00.0000001`.

### PU-025. Reconocer doble blanco

- **Clase:** `DominoAllFives.Server.Tests.Gameplay.TileTests`.
- **Caso ejecutable:** `IsDouble_BlankDouble_ReturnsTrue`.
- **Origen:** [TileTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/TileTests.cs#L38).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Ficha 0-0.
- **Postcondiciones:** Ficha conservada.
- **Resultado esperado:** true.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `d7f5940e-24b2-3d7a-0f2d-d2e89a2703ad`, duración `00:00:00.0000001`.

### PU-026. Descartar doble con valores distintos

- **Clase:** `DominoAllFives.Server.Tests.Gameplay.TileTests`.
- **Caso ejecutable:** `IsDouble_DifferentValues_ReturnsFalse`.
- **Origen:** [TileTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/TileTests.cs#L25).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Ficha 2-5.
- **Postcondiciones:** Ficha conservada.
- **Resultado esperado:** false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `77f46d4a-19a6-64e5-5848-bebe14b14282`, duración `00:00:00.0000001`.

### PU-027. Reconocer doble

- **Clase:** `DominoAllFives.Server.Tests.Gameplay.TileTests`.
- **Caso ejecutable:** `IsDouble_EqualValues_ReturnsTrue`.
- **Origen:** [TileTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/TileTests.cs#L12).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Ficha 3-3.
- **Postcondiciones:** Ficha conservada.
- **Resultado esperado:** true.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `4480f842-f0c3-6038-7ccd-32302c41944d`, duración `00:00:00.0000001`.

### PU-028. Reconocer coincidencia con primer valor

- **Clase:** `DominoAllFives.Server.Tests.Gameplay.TileTests`.
- **Caso ejecutable:** `Matches_FirstValue_ReturnsTrue`.
- **Origen:** [TileTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/TileTests.cs#L90).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Ficha 2-5; consulta 2.
- **Postcondiciones:** Ficha conservada.
- **Resultado esperado:** true.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `1395ed5e-b98c-49ac-9137-d46ca020bc85`, duración `00:00:00.0000001`.

### PU-029. Reconocer coincidencia con segundo valor

- **Clase:** `DominoAllFives.Server.Tests.Gameplay.TileTests`.
- **Caso ejecutable:** `Matches_SecondValue_ReturnsTrue`.
- **Origen:** [TileTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/TileTests.cs#L103).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Ficha 2-5; consulta 5.
- **Postcondiciones:** Ficha conservada.
- **Resultado esperado:** true.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `2a528d34-303e-ea14-d15d-9a7ec1c4c875`, duración `00:00:00.0000001`.

### PU-030. Descartar coincidencia ausente

- **Clase:** `DominoAllFives.Server.Tests.Gameplay.TileTests`.
- **Caso ejecutable:** `Matches_ValueNotOnTile_ReturnsFalse`.
- **Origen:** [TileTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/TileTests.cs#L116).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Ficha 2-5; consulta 4.
- **Postcondiciones:** Ficha conservada.
- **Resultado esperado:** false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f013f76c-830a-32a6-1431-90a8893a4904`, duración `00:00:00.0000001`.

### PU-031. Sumar doble blanco

- **Clase:** `DominoAllFives.Server.Tests.Gameplay.TileTests`.
- **Caso ejecutable:** `TotalPips_BlankDouble_ReturnsZero`.
- **Origen:** [TileTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/TileTests.cs#L64).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Ficha 0-0.
- **Postcondiciones:** Ficha conservada.
- **Resultado esperado:** 0.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `73df3cb5-7076-4624-0b5a-0a59d08a3def`, duración `00:00:00.0000001`.

### PU-032. Sumar valores de ficha

- **Clase:** `DominoAllFives.Server.Tests.Gameplay.TileTests`.
- **Caso ejecutable:** `TotalPips_DifferentValues_ReturnsTheirSum`.
- **Origen:** [TileTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/TileTests.cs#L51).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Ficha 2-5.
- **Postcondiciones:** Ficha conservada.
- **Resultado esperado:** 7.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `c206c0f9-be1c-f48d-445d-d0514bef9be5`, duración `00:00:00.0000001`.

### PU-033. Sumar doble máximo

- **Clase:** `DominoAllFives.Server.Tests.Gameplay.TileTests`.
- **Caso ejecutable:** `TotalPips_HighestDouble_ReturnsTwelve`.
- **Origen:** [TileTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/TileTests.cs#L77).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Ficha 6-6.
- **Postcondiciones:** Ficha conservada.
- **Resultado esperado:** 12.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `4a849885-7d72-bfd3-d4d4-e05d3eaada8f`, duración `00:00:00.0000001`.

### PU-034. Excluir extremo morado durante bloqueo

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Evaluate_PurpleEnd_IsExcludedDuringNextTurn`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L370).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Tablero 5-3 seguido de 3-5 morada en turno 1.
- **Postcondiciones:** PlayScoring evalúa las bases de puntuación de los turnos 2 y 3 sin modificar el tablero.
- **Resultado esperado:** 5 puntos en turno 2; 10 en turno 3.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `6051d28d-8e22-fbfa-580d-965294259ba4`, duración `00:00:00.0020000`.

### PU-035. Cancelar partida activa

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Cancel_ActiveMatch_HasNoWinnerAndPreventsFurtherMoves`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L560).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Match con dos jugadores; luego se intenta Draw.
- **Postcondiciones:** Cancelación conserva ausencia de ganador y rechaza nuevas acciones.
- **Resultado esperado:** Phase=Cancelled; cero ganadores; MatchNotInProgress al robar.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `04d1aee4-efe3-8d2b-b9f9-44736c4325bd`, duración `00:00:00.0070000`.

### PU-036. Evitar segunda transición al cancelar

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Cancel_RepeatedRequest_ProducesOnlyOneVersionChange`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L179).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Partida ya cancelada; versión anterior capturada.
- **Postcondiciones:** Sin segundo incremento de versión.
- **Resultado esperado:** Versión conservada; cero ganadores.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `1426274a-9d96-3945-88f0-2da32fc9f5d2`, duración `00:00:00.0010000`.

### PU-037. Generar composición del mazo

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Create_FullDeck_HasUniqueTilesAndFiveSpecialPowers`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L271).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** DeckGenerator.Generate sin servicios externos.
- **Postcondiciones:** Mazo generado.
- **Resultado esperado:** 28 identificadores distintos; exactamente 5 poderes.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `221e74bc-b28b-4955-3cfb-427d5a0d90fe`, duración `00:00:00.0010000`.

### PU-038. Proteger ficha del dominio frente a modificación del contrato

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `CreateView_ModifiedNetworkTile_DoesNotChangeDomain`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L545).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Match y contrato de mano creado en memoria.
- **Postcondiciones:** Modificar FirstValue del contrato a 999 no altera la ficha original.
- **Resultado esperado:** FirstValue del dominio conserva el valor previo.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `518ef849-def0-728e-a8ef-a68ea75edef7`, duración `00:00:00.0010000`.

### PU-039. Robar hasta obtener jugada

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Draw_NoPlayableTile_DrawsUntilPlayableWithoutAdvancingTurn`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L450).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** 6-6 abierta; mano del jugador 2 sin jugada; pozo controlado.
- **Postcondiciones:** Jugador 2 conserva turno y recibe una ficha.
- **Resultado esperado:** Mano 8; pozo 13; jugador actual 2; versión 2.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `6df9bb9a-556f-d6a3-09ca-c819657d892d`, duración `00:00:00.0030000`.

### PU-040. Rechazar robo con mano jugable

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Draw_PlayableHand_RejectsWithoutConsumingStock`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L156).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Partida recién creada con mano jugable.
- **Postcondiciones:** Pozo y versión intactos.
- **Resultado esperado:** DrawNotAllowed; mismo StockCount; versión 0.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `cb7f5087-2056-c12e-40f6-e6c976d8c6c4`, duración `00:00:00.0000001`.

### PU-041. Completar partida mediante acciones legales

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Match_LegalAutomatedPlay_CompletesAndConservesTiles(2)`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L595).
- **Datos:** `playerCount=2`
- **Precondiciones:** 2 jugadores; objetivo 100; máximo 5000 acciones; barajado variable.
- **Postcondiciones:** Partida completa conservando fichas en cada transición.
- **Resultado esperado:** Phase=Completed; máximo de puntos al menos 100; total de fichas siempre 28.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `433e09b3-a905-b40d-5f4e-46847ae774e2`, duración `00:00:00.0040000`.

### PU-042. Completar partida mediante acciones legales

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Match_LegalAutomatedPlay_CompletesAndConservesTiles(3)`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L595).
- **Datos:** `playerCount=3`
- **Precondiciones:** 3 jugadores; objetivo 100; máximo 5000 acciones; barajado variable.
- **Postcondiciones:** Partida completa conservando fichas en cada transición.
- **Resultado esperado:** Phase=Completed; máximo de puntos al menos 100; total de fichas siempre 28.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `2603d1ea-c142-8f0f-423f-4b5dcc720bb2`, duración `00:00:00.0000001`.

### PU-043. Completar partida mediante acciones legales

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Match_LegalAutomatedPlay_CompletesAndConservesTiles(4)`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L595).
- **Datos:** `playerCount=4`
- **Precondiciones:** 4 jugadores; objetivo 100; máximo 5000 acciones; barajado variable.
- **Postcondiciones:** Partida completa conservando fichas en cada transición.
- **Resultado esperado:** Phase=Completed; máximo de puntos al menos 100; total de fichas siempre 28.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `28ab9d51-ef3b-07c0-2b0f-cbee9c0e7d52`, duración `00:00:00.0020000`.

### PU-044. Verificar cantidades del reparto inicial

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Match_NewRound_DealsDocumentedHandSize(2,7,14)`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L253).
- **Datos:** `count=2; size=7; stock=14`
- **Precondiciones:** 2 jugadores; mazo generado completo.
- **Postcondiciones:** Manos y pozo repartidos.
- **Resultado esperado:** Cada mano tiene 7 fichas; pozo tiene 14.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a618b8e2-64fd-dfdf-1922-9d2337f33f8f`, duración `00:00:00.0010000`.

### PU-045. Verificar cantidades del reparto inicial

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Match_NewRound_DealsDocumentedHandSize(3,5,13)`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L253).
- **Datos:** `count=3; size=5; stock=13`
- **Precondiciones:** 3 jugadores; mazo generado completo.
- **Postcondiciones:** Manos y pozo repartidos.
- **Resultado esperado:** Cada mano tiene 5 fichas; pozo tiene 13.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `aaf27106-7dcf-84c3-1187-e21e5c0e2e63`, duración `00:00:00.0000001`.

### PU-046. Verificar cantidades del reparto inicial

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Match_NewRound_DealsDocumentedHandSize(4,5,8)`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L253).
- **Datos:** `count=4; size=5; stock=8`
- **Precondiciones:** 4 jugadores; mazo generado completo.
- **Postcondiciones:** Manos y pozo repartidos.
- **Resultado esperado:** Cada mano tiene 5 fichas; pozo tiene 8.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ad57aa7c-6cc4-3d46-29b0-d4c150c01255`, duración `00:00:00.0000001`.

### PU-047. Cerrar ronda y conservar sus manos

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Match_RoundFinishes_RevealsPreviousHandsAndDealsNewRound`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L223).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Dos jugadores; objetivo 250; mazo inicial fijo; rondas siguientes generadas con DeckGenerator; máximo 1000 acciones.
- **Postcondiciones:** Resumen anterior conservado y segunda ronda repartida.
- **Resultado esperado:** LastRound de ronda 1 con dos manos; ronda actual 2; manos de siete; el jugador actual posee la ficha de salida requerida.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `6d867a4b-1ebc-37e1-bc9e-a74d05b4c5dc`, duración `00:00:00.0010000`.

### PU-048. Rechazar objetivo no admitido

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Match_UnsupportedTarget_RejectsInput(0)`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L109).
- **Datos:** `targetPoints=0`
- **Precondiciones:** targetPoints=0; dos jugadores distintos.
- **Postcondiciones:** No se construye partida válida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `246fd5ff-fea3-e78e-ef61-1480248f30fd`, duración `00:00:00.0000001`.

### PU-049. Rechazar objetivo no admitido

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Match_UnsupportedTarget_RejectsInput(125)`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L109).
- **Datos:** `targetPoints=125`
- **Precondiciones:** targetPoints=125; dos jugadores distintos.
- **Postcondiciones:** No se construye partida válida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `7c8484f1-1282-360c-a1a5-fda15c3de1fc`, duración `00:00:00.0000001`.

### PU-050. Rechazar objetivo no admitido

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Match_UnsupportedTarget_RejectsInput(300)`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L109).
- **Datos:** `targetPoints=300`
- **Precondiciones:** targetPoints=300; dos jugadores distintos.
- **Postcondiciones:** No se construye partida válida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `5929cb7a-33d7-c11a-2d26-f05e2a6ec4c6`, duración `00:00:00.0000001`.

### PU-051. Rechazar objetivo no admitido

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Match_UnsupportedTarget_RejectsInput(99)`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L109).
- **Datos:** `targetPoints=99`
- **Precondiciones:** targetPoints=99; dos jugadores distintos.
- **Postcondiciones:** No se construye partida válida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `95a20b5f-cf4f-945c-56bf-9f2b45188437`, duración `00:00:00.0000001`.

### PU-052. Rechazar pase con pozo disponible

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Pass_StockNotEmpty_IsRejected`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L473).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Match recién creado.
- **Postcondiciones:** Pase rechazado.
- **Resultado esperado:** MatchRuleException con Issue=PassNotAllowed.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `c37a664c-71fe-d7a7-2e62-f3e07e07fcc2`, duración `00:00:00.0000001`.

### PU-053. Rechazar ficha incompatible

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Place_MismatchedTile_DoesNotMutateBoard`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L314).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Tablero abierto con 2-3; intento 4-6 al extremo derecho.
- **Postcondiciones:** Tablero conserva su única ficha.
- **Resultado esperado:** InvalidPlacement; Tiles.Count=1.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8b72929d-ceff-a297-10fe-a3c511ae407d`, duración `00:00:00.0000001`.

### PU-054. Abrir tablero con doble

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Place_OpeningDouble_EnablesFourEndsAndCountsItOnce`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L288).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Board vacío; ficha 5-5.
- **Postcondiciones:** Tablero abierto.
- **Resultado esperado:** 4 extremos; puntuación 10.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ea7ee875-a1f9-02d4-2f15-8b6d7ddc1996`, duración `00:00:00.0000001`.

### PU-055. Abrir tablero sin doble

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Place_OpeningNonDouble_EnablesTwoEnds`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L301).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Board vacío; ficha 2-3.
- **Postcondiciones:** Tablero abierto.
- **Resultado esperado:** 2 extremos; puntuación 5.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `3684d44c-29b7-804b-ee4a-f8543b347306`, duración `00:00:00.0000001`.

### PU-056. Limitar bloqueo al turno siguiente

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Place_Purple_BlocksOnlyNextTurnAndExcludesItsPoints`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L348).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** 2-3 abierta y 3-5 morada derecha en turno 1.
- **Postcondiciones:** Legalidad evaluada para 5-6 en turnos sucesivos.
- **Resultado esperado:** Bloqueado en turno 2; liberado en 3; BlockedTurn=2.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `c70d6742-a804-34d6-cae0-b41b2cfe0ff6`, duración `00:00:00.0000001`.

### PU-057. Puntuar doble terminal

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Place_TerminalDouble_CountsBothHalves`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L336).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** 5-0 abierta; colocar 5-5 a la izquierda.
- **Postcondiciones:** Ambas mitades del doble aportan puntos.
- **Resultado esperado:** Puntuación de tablero 10.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `7732e30d-c66a-cb82-861a-776911c72a8b`, duración `00:00:00.0000001`.

### PU-058. Rechazar extremo indefinido

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Place_UndefinedEnd_PreservesBoard(-1)`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L134).
- **Datos:** `invalidEnd=-1`
- **Precondiciones:** Board vacío; ficha 6-6; extremo=-1.
- **Postcondiciones:** Sin fichas ni extremos agregados.
- **Resultado esperado:** InvalidPlacement; Tiles.Count=0; Ends.Count=0.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ccd67b74-ac8a-33f2-12e7-8632a427dda0`, duración `00:00:00.0000001`.

### PU-059. Rechazar extremo indefinido

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Place_UndefinedEnd_PreservesBoard(4)`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L134).
- **Datos:** `invalidEnd=4`
- **Precondiciones:** Board vacío; ficha 6-6; extremo=4.
- **Postcondiciones:** Sin fichas ni extremos agregados.
- **Resultado esperado:** InvalidPlacement; Tiles.Count=0; Ends.Count=0.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `09870fac-14eb-7ce8-ce4e-3f631dd002dd`, duración `00:00:00.0000001`.

### PU-060. Exigir ficha de salida seleccionada

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Play_DifferentOpeningTile_IsRejectedWithoutMutation`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L199).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Jugador de salida intenta otra ficha propia.
- **Postcondiciones:** Tablero y versión intactos.
- **Resultado esperado:** OpeningTileRequired; versión 0; tablero vacío.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `44b38904-eea1-2929-a57b-1f5442349a42`, duración `00:00:00.0010000`.

### PU-061. Duplicar premio de ficha roja

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Play_RedOpening_DoublesOnlyMovePoints`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L431).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Jugador 1 posee 5-5 roja obligatoria para salir.
- **Postcondiciones:** Premio acreditado y versión incrementada.
- **Resultado esperado:** 20 puntos para jugador 1; versión 1.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `2b3aef87-f36c-76e0-5cfd-11d43bf6b134`, duración `00:00:00.0010000`.

### PU-062. Rechazar jugada con versión obsoleta

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Play_StaleVersion_PreservesState`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L385).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Partida en versión 0; se solicita versión -1.
- **Postcondiciones:** Sin colocación ni avance de versión.
- **Resultado esperado:** StaleVersion; versión 0; tablero vacío.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `7d115d65-6210-d150-eccc-6852cb3e35a6`, duración `00:00:00.0010000`.

### PU-063. Rechazar ficha no poseída

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Play_UnownedTile_IsRejected`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L408).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Jugador actual intenta TileId=999.
- **Postcondiciones:** Jugada rechazada.
- **Resultado esperado:** MatchRuleException con Issue=TileNotOwned.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `0fb0669f-3c25-0902-7a95-e7a268e5f939`, duración `00:00:00.0000001`.

### PU-064. Rechazar identidad o valores de ficha inválidos

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Tile_InvalidIdentityOrPips_RejectsInput(0,1,2)`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L87).
- **Datos:** `tileId=0; first=1; second=2`
- **Precondiciones:** tileId=0; first=1; second=2; sin poder.
- **Postcondiciones:** No se crea ficha válida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `9def4aae-bcfa-fc22-366d-eb5a14a7493b`, duración `00:00:00.0000001`.

### PU-065. Rechazar identidad o valores de ficha inválidos

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Tile_InvalidIdentityOrPips_RejectsInput(1,-1,2)`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L87).
- **Datos:** `tileId=1; first=-1; second=2`
- **Precondiciones:** tileId=1; first=-1; second=2; sin poder.
- **Postcondiciones:** No se crea ficha válida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `163fcfc2-6492-e2a2-7336-0a03fb23b403`, duración `00:00:00.0000001`.

### PU-066. Rechazar identidad o valores de ficha inválidos

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Tile_InvalidIdentityOrPips_RejectsInput(1,1,-1)`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L87).
- **Datos:** `tileId=1; first=1; second=-1`
- **Precondiciones:** tileId=1; first=1; second=-1; sin poder.
- **Postcondiciones:** No se crea ficha válida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `2e8ee6d8-d602-405b-716c-1515036ad029`, duración `00:00:00.0000001`.

### PU-067. Rechazar identidad o valores de ficha inválidos

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Tile_InvalidIdentityOrPips_RejectsInput(1,1,7)`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L87).
- **Datos:** `tileId=1; first=1; second=7`
- **Precondiciones:** tileId=1; first=1; second=7; sin poder.
- **Postcondiciones:** No se crea ficha válida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `47c810c8-6377-2bfa-7624-e7c66e7e66ad`, duración `00:00:00.0000001`.

### PU-068. Rechazar identidad o valores de ficha inválidos

- **Clase:** `DominoAllFives.Server.Tests.GameplayTests`.
- **Caso ejecutable:** `Tile_InvalidIdentityOrPips_RejectsInput(1,7,2)`.
- **Origen:** [GameplayTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/GameplayTests.cs#L87).
- **Datos:** `tileId=1; first=7; second=2`
- **Precondiciones:** tileId=1; first=7; second=2; sin poder.
- **Postcondiciones:** No se crea ficha válida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `df4de53d-8c72-03a3-56f3-c3e10b345bb1`, duración `00:00:00.0000001`.

### PU-069. Verificar metadatos de callbacks

- **Clase:** `DominoAllFives.Server.Tests.LobbyContractTests`.
- **Caso ejecutable:** `CallbackContract_AllOperations_AreOneWay`.
- **Origen:** [LobbyContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyContractTests.cs#L72).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Reflexión sobre interfaz de callback; sin canales.
- **Postcondiciones:** Contrato inspeccionado en memoria.
- **Resultado esperado:** Todos los OperationContract tienen IsOneWay=true.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `6b87eae7-d345-6f75-bd3a-53187c0b3bed`, duración `00:00:00.0080000`.

### PU-070. Conservar valor serializado de LobbyIssue

- **Clase:** `DominoAllFives.Server.Tests.LobbyContractTests`.
- **Caso ejecutable:** `Serialize_RenamedLobbyIssue_PreservesPublishedValue(Full,"LobbyFull")`.
- **Origen:** [LobbyContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyContractTests.cs#L19).
- **Datos:** `issue=Full; expectedWireValue="LobbyFull"`
- **Precondiciones:** issue=Full; DataContractSerializer y MemoryStream.
- **Postcondiciones:** Valor escrito y reconstruido en memoria.
- **Resultado esperado:** Texto XML="LobbyFull"; enum reconstruido igual a Full.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `e39ea699-a023-7b5c-9b15-e39006711c42`, duración `00:00:00.0000001`.

### PU-071. Conservar valor serializado de LobbyIssue

- **Clase:** `DominoAllFives.Server.Tests.LobbyContractTests`.
- **Caso ejecutable:** `Serialize_RenamedLobbyIssue_PreservesPublishedValue(NotFound,"LobbyNotFound")`.
- **Origen:** [LobbyContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyContractTests.cs#L19).
- **Datos:** `issue=NotFound; expectedWireValue="LobbyNotFound"`
- **Precondiciones:** issue=NotFound; DataContractSerializer y MemoryStream.
- **Postcondiciones:** Valor escrito y reconstruido en memoria.
- **Resultado esperado:** Texto XML="LobbyNotFound"; enum reconstruido igual a NotFound.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `eb262257-55bc-0c70-45fb-3f502e3edae2`, duración `00:00:00.0050000`.

### PU-072. Conservar valor serializado de LobbyIssue

- **Clase:** `DominoAllFives.Server.Tests.LobbyContractTests`.
- **Caso ejecutable:** `Serialize_RenamedLobbyIssue_PreservesPublishedValue(Unavailable,"LobbyUnavailable")`.
- **Origen:** [LobbyContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyContractTests.cs#L19).
- **Datos:** `issue=Unavailable; expectedWireValue="LobbyUnavailable"`
- **Precondiciones:** issue=Unavailable; DataContractSerializer y MemoryStream.
- **Postcondiciones:** Valor escrito y reconstruido en memoria.
- **Resultado esperado:** Texto XML="LobbyUnavailable"; enum reconstruido igual a Unavailable.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f7a5a896-c30b-fa93-5784-20b3f800c148`, duración `00:00:00.0000001`.

### PU-073. Verificar firmas de creación y unión

- **Clase:** `DominoAllFives.Server.Tests.LobbyContractTests`.
- **Caso ejecutable:** `ServiceContract_CreateAndJoin_ReturnVoid`.
- **Origen:** [LobbyContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyContractTests.cs#L60).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Reflexión sobre ILobbyService.
- **Postcondiciones:** Firmas inspeccionadas sin ejecutar servicio.
- **Resultado esperado:** CreateLobby y JoinLobby retornan void.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `9748cd37-dae3-4a6d-b45c-2fd81d37ae05`, duración `00:00:00.0000001`.

### PU-074. Verificar metadatos dúplex de lobby

- **Clase:** `DominoAllFives.Server.Tests.LobbyContractTests`.
- **Caso ejecutable:** `ServiceContract_Lobby_PreservesDuplexSessionConfiguration`.
- **Origen:** [LobbyContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyContractTests.cs#L42).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Reflexión sobre ILobbyService.
- **Postcondiciones:** Atributos inspeccionados sin alojar servicio.
- **Resultado esperado:** CallbackContract=ILobbyCallback; SessionMode.Required.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `89c52fa2-5e34-078e-6fc3-3108b94e4122`, duración `00:00:00.0000001`.

### PU-075. Rechazar dependencia manager nula

- **Clase:** `DominoAllFives.Server.Tests.LobbyControllerTests`.
- **Caso ejecutable:** `Constructor_NullManager_ThrowsArgumentNullException`.
- **Origen:** [LobbyControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyControllerTests.cs#L15).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** LobbyManager null.
- **Postcondiciones:** Controller no construido.
- **Resultado esperado:** ArgumentNullException.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `fb1b91be-13f3-b569-43a4-1466010c3571`, duración `00:00:00.0010000`.

### PU-076. Rechazar nombre vacío

- **Clase:** `DominoAllFives.Server.Tests.LobbyControllerTests`.
- **Caso ejecutable:** `CreateLobby_BlankUsername_ThrowsArgumentException`.
- **Origen:** [LobbyControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyControllerTests.cs#L81).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Jugador con Username de espacios; configuración válida.
- **Postcondiciones:** Validación del controller rechaza antes de registrar lobby.
- **Resultado esperado:** ArgumentException.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `e9cf10e7-0139-6b93-0770-eb10e07211ad`, duración `00:00:00.0010000`.

### PU-077. Rechazar límite de jugadores

- **Clase:** `DominoAllFives.Server.Tests.LobbyControllerTests`.
- **Caso ejecutable:** `CreateLobby_InvalidPlayerLimit_ThrowsSpecificIssue(1)`.
- **Origen:** [LobbyControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyControllerTests.cs#L27).
- **Datos:** `maximumPlayers=1`
- **Precondiciones:** MaxPlayers=1; objetivo 100; jugador válido.
- **Postcondiciones:** No se registra lobby.
- **Resultado esperado:** LobbyRuleException con Issue=InvalidPlayerLimit.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `1aad7d82-d46b-d7bb-bae7-2a78a95c2380`, duración `00:00:00.0010000`.

### PU-078. Rechazar límite de jugadores

- **Clase:** `DominoAllFives.Server.Tests.LobbyControllerTests`.
- **Caso ejecutable:** `CreateLobby_InvalidPlayerLimit_ThrowsSpecificIssue(5)`.
- **Origen:** [LobbyControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyControllerTests.cs#L27).
- **Datos:** `maximumPlayers=5`
- **Precondiciones:** MaxPlayers=5; objetivo 100; jugador válido.
- **Postcondiciones:** No se registra lobby.
- **Resultado esperado:** LobbyRuleException con Issue=InvalidPlayerLimit.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a386c277-22a1-9b9b-d0b7-1a15813f6f4f`, duración `00:00:00.0010000`.

### PU-079. Rechazar objetivo de lobby no admitido

- **Clase:** `DominoAllFives.Server.Tests.LobbyControllerTests`.
- **Caso ejecutable:** `CreateLobby_InvalidTargetPoints_ThrowsSpecificIssue`.
- **Origen:** [LobbyControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyControllerTests.cs#L42).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** MaxPlayers=4; TargetPoints=300; jugador válido.
- **Postcondiciones:** No se registra lobby.
- **Resultado esperado:** LobbyRuleException con Issue=InvalidTargetPoints.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `89fa24ce-98c4-7d7b-5755-6ede65b95c40`, duración `00:00:00.0010000`.

### PU-080. Rechazar código de lobby inválido

- **Clase:** `DominoAllFives.Server.Tests.LobbyControllerTests`.
- **Caso ejecutable:** `JoinLobby_InvalidCode_ThrowsArgumentException("   ")`.
- **Origen:** [LobbyControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyControllerTests.cs#L59).
- **Datos:** `lobbyCode="   "`
- **Precondiciones:** lobbyCode="   "; jugador válido.
- **Postcondiciones:** No se consulta ni se incorpora participante.
- **Resultado esperado:** ArgumentException o subtipo ArgumentNullException.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `afee8a84-c53f-0b44-4bff-8aa2a9945b30`, duración `00:00:00.0010000`.

### PU-081. Rechazar código de lobby inválido

- **Clase:** `DominoAllFives.Server.Tests.LobbyControllerTests`.
- **Caso ejecutable:** `JoinLobby_InvalidCode_ThrowsArgumentException("")`.
- **Origen:** [LobbyControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyControllerTests.cs#L59).
- **Datos:** `lobbyCode=""`
- **Precondiciones:** lobbyCode=""; jugador válido.
- **Postcondiciones:** No se consulta ni se incorpora participante.
- **Resultado esperado:** ArgumentException o subtipo ArgumentNullException.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `020a9172-1afc-3afc-e4d3-2f8296f6cd0d`, duración `00:00:00.0010000`.

### PU-082. Rechazar código de lobby inválido

- **Clase:** `DominoAllFives.Server.Tests.LobbyControllerTests`.
- **Caso ejecutable:** `JoinLobby_InvalidCode_ThrowsArgumentException(null)`.
- **Origen:** [LobbyControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyControllerTests.cs#L59).
- **Datos:** `lobbyCode=null`
- **Precondiciones:** lobbyCode=null; jugador válido.
- **Postcondiciones:** No se consulta ni se incorpora participante.
- **Resultado esperado:** ArgumentException o subtipo ArgumentNullException.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `079e20ca-fd84-1b00-8290-fe6ce6ad6727`, duración `00:00:00.0020000`.

### PU-083. Solicitar la salida de un invitado ajeno a la sala

- **Clase:** `DominoAllFives.Server.Tests.LobbyControllerTests`.
- **Caso ejecutable:** `LeaveLobby_UnknownGuest_ReturnsPlayerNotInLobby`.
- **Origen:** [LobbyControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyControllerTests.cs#L96).
- **Datos:** Identificador de participación -1.
- **Precondiciones:** El invitado no pertenece a ninguna sala.
- **Postcondiciones:** Se rechaza la salida.
- **Resultado esperado:** LobbyRuleException con PlayerNotInLobby.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `aee27ef1-7d9c-293c-6891-360cf003ab3b`, duración `00:00:00.0010000`.

### PU-084. Rechazar ID al abandonar lobby

- **Clase:** `DominoAllFives.Server.Tests.LobbyControllerTests`.
- **Caso ejecutable:** `LeaveLobby_InvalidPlayerId_ThrowsArgumentOutOfRangeException(0)`.
- **Origen:** [LobbyControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyControllerTests.cs#L70).
- **Datos:** `playerId=0`
- **Precondiciones:** playerId=0.
- **Postcondiciones:** No se solicita salida al manager.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `abe5aa41-3b31-205f-1f5e-8bbedfe10090`, duración `00:00:00.0000001`.

### PU-085. Conservar código de rechazo de negocio

- **Clase:** `DominoAllFives.Server.Tests.LobbyRuleExceptionTests`.
- **Caso ejecutable:** `Constructor_DefinedIssue_PreservesIssue(Full)`.
- **Origen:** [LobbyRuleExceptionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyRuleExceptionTests.cs#L14).
- **Datos:** `issue=Full`
- **Precondiciones:** Valor definido del enum de la excepción: Full.
- **Postcondiciones:** Excepción construida con Issue inmutable.
- **Resultado esperado:** Issue igual a Full.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `c864c858-4bf5-af67-87fa-21ba6c7977af`, duración `00:00:00.0000001`.

### PU-086. Conservar código de rechazo de negocio

- **Clase:** `DominoAllFives.Server.Tests.LobbyRuleExceptionTests`.
- **Caso ejecutable:** `Constructor_DefinedIssue_PreservesIssue(InsufficientPlayers)`.
- **Origen:** [LobbyRuleExceptionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyRuleExceptionTests.cs#L14).
- **Datos:** `issue=InsufficientPlayers`
- **Precondiciones:** Valor definido del enum de la excepción: InsufficientPlayers.
- **Postcondiciones:** Excepción construida con Issue inmutable.
- **Resultado esperado:** Issue igual a InsufficientPlayers.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `0949de6e-94a8-a58e-8479-d58be053ebb7`, duración `00:00:00.0000001`.

### PU-087. Conservar código de rechazo de negocio

- **Clase:** `DominoAllFives.Server.Tests.LobbyRuleExceptionTests`.
- **Caso ejecutable:** `Constructor_DefinedIssue_PreservesIssue(NotFound)`.
- **Origen:** [LobbyRuleExceptionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyRuleExceptionTests.cs#L14).
- **Datos:** `issue=NotFound`
- **Precondiciones:** Valor definido del enum de la excepción: NotFound.
- **Postcondiciones:** Excepción construida con Issue inmutable.
- **Resultado esperado:** Issue igual a NotFound.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `cb74bf40-8ec6-d27d-400d-c1ff87da9f2f`, duración `00:00:00.0000001`.

### PU-088. Rechazar código de negocio indefinido

- **Clase:** `DominoAllFives.Server.Tests.LobbyRuleExceptionTests`.
- **Caso ejecutable:** `Constructor_UndefinedIssue_ThrowsArgumentOutOfRangeException`.
- **Origen:** [LobbyRuleExceptionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyRuleExceptionTests.cs#L24).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Enum convertido desde int.MaxValue.
- **Postcondiciones:** No se construye una excepción de negocio válida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a472257a-9354-2423-e397-39288c21a02f`, duración `00:00:00.0000001`.

### PU-089. Verificar metadatos de callbacks

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `CallbackContract_AllOperations_AreOneWay`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L179).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Reflexión sobre interfaz de callback; sin canales.
- **Postcondiciones:** Contrato inspeccionado en memoria.
- **Resultado esperado:** Todos los OperationContract tienen IsOneWay=true.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `e0939e2b-3192-9504-2c4d-ef1de3d7c921`, duración `00:00:00.0000001`.

### PU-090. Verificar metadatos dúplex de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `ServiceContract_Match_PreservesDuplexSessionConfiguration`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L139).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Reflexión sobre IMatchService.
- **Postcondiciones:** Atributos inspeccionados sin alojar servicio.
- **Resultado esperado:** CallbackContract=IMatchCallback; SessionMode.Required.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `017d559c-f43a-ff2c-7bd7-27c8c47e18f1`, duración `00:00:00.0000001`.

### PU-091. Verificar apertura de sesión de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `ServiceContract_OpenSession_IsOnlyInitiatingOperation`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L157).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Métodos de IMatchService inspeccionados por reflexión.
- **Postcondiciones:** Ciclo de sesión publicado conservado.
- **Resultado esperado:** Solo OpenMatchSession tiene IsInitiating=true.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `d41832d3-029a-7e6c-4fb1-95ffe51314df`, duración `00:00:00.0000001`.

### PU-092. Conservar objetivo admitido de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_AllowedTarget_PreservesTarget(100)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L92).
- **Datos:** `target=100`
- **Precondiciones:** target=100; mazo fijo y dos participantes.
- **Postcondiciones:** Partida construida.
- **Resultado esperado:** TargetPoints=100.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `5a45d1cc-2f72-0f74-e397-b25b75711762`, duración `00:00:00.0000001`.

### PU-093. Conservar objetivo admitido de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_AllowedTarget_PreservesTarget(150)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L92).
- **Datos:** `target=150`
- **Precondiciones:** target=150; mazo fijo y dos participantes.
- **Postcondiciones:** Partida construida.
- **Resultado esperado:** TargetPoints=150.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `d24abd9f-02c0-8b6e-2ae8-5419942b2b21`, duración `00:00:00.0000001`.

### PU-094. Conservar objetivo admitido de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_AllowedTarget_PreservesTarget(200)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L92).
- **Datos:** `target=200`
- **Precondiciones:** target=200; mazo fijo y dos participantes.
- **Postcondiciones:** Partida construida.
- **Resultado esperado:** TargetPoints=200.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `2df72624-5334-afc0-23a6-1b3fe8b3920c`, duración `00:00:00.0000001`.

### PU-095. Conservar objetivo admitido de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_AllowedTarget_PreservesTarget(250)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L92).
- **Datos:** `target=250`
- **Precondiciones:** target=250; mazo fijo y dos participantes.
- **Postcondiciones:** Partida construida.
- **Resultado esperado:** TargetPoints=250.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `4386191b-0914-44f7-2634-bcea2a4909bc`, duración `00:00:00.0000001`.

### PU-096. Rechazar composición de mazo inválida

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_InvalidDeck_RejectsBeforeDealing(0,System.ArgumentNullException)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L123).
- **Datos:** `scenario=0, System.ArgumentNullException`
- **Precondiciones:** Mazo null.
- **Postcondiciones:** Constructor rechazado antes de repartir.
- **Resultado esperado:** ArgumentNullException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ccf1a9e0-f7cf-c828-c437-92c8b6635978`, duración `00:00:00.0000001`.

### PU-097. Rechazar composición de mazo inválida

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_InvalidDeck_RejectsBeforeDealing(1,System.ArgumentException)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L123).
- **Datos:** `scenario=1, System.ArgumentException`
- **Precondiciones:** Mazo de 27 fichas.
- **Postcondiciones:** Constructor rechazado antes de repartir.
- **Resultado esperado:** ArgumentException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8edfa012-11f4-ce36-7424-e5f06df6e695`, duración `00:00:00.0000001`.

### PU-098. Rechazar composición de mazo inválida

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_InvalidDeck_RejectsBeforeDealing(2,System.ArgumentException)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L123).
- **Datos:** `scenario=2, System.ArgumentException`
- **Precondiciones:** Una ficha null.
- **Postcondiciones:** Constructor rechazado antes de repartir.
- **Resultado esperado:** ArgumentException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `6e35c03c-549f-59e0-bcfa-6936804a95e3`, duración `00:00:00.0000001`.

### PU-099. Rechazar composición de mazo inválida

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_InvalidDeck_RejectsBeforeDealing(3,System.ArgumentException)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L123).
- **Datos:** `scenario=3, System.ArgumentException`
- **Precondiciones:** Identificador repetido entre fichas de valores distintos.
- **Postcondiciones:** Constructor rechazado antes de repartir.
- **Resultado esperado:** ArgumentException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `cecf6fac-1c09-853a-26ff-d05bafbf6bbb`, duración `00:00:00.0000001`.

### PU-100. Rechazar composición de mazo inválida

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_InvalidDeck_RejectsBeforeDealing(4,System.ArgumentException)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L123).
- **Datos:** `scenario=4, System.ArgumentException`
- **Precondiciones:** Valores 0-1 y 1-0 repetidos con IDs distintos.
- **Postcondiciones:** Constructor rechazado antes de repartir.
- **Resultado esperado:** ArgumentException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ae133670-4f48-56aa-7b40-d6028cc9d262`, duración `00:00:00.0000001`.

### PU-101. Rechazar composición de mazo inválida

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_InvalidDeck_RejectsBeforeDealing(5,System.ArgumentException)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L123).
- **Datos:** `scenario=5, System.ArgumentException`
- **Precondiciones:** Seis fichas con poder Block.
- **Postcondiciones:** Constructor rechazado antes de repartir.
- **Resultado esperado:** ArgumentException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `9a7361a9-cb01-ef9b-165f-0ae41845b85f`, duración `00:00:00.0000001`.

### PU-102. Rechazar identidad o dependencia de Match

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_InvalidIdentity_ReportsArgument(0,"matchId",System.ArgumentOutOfRangeException)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L200).
- **Datos:** `scenario=0; parameterName="matchId"; exceptionType=System.ArgumentOutOfRangeException`
- **Precondiciones:** matchId=0.
- **Postcondiciones:** La construcción de Match se rechaza antes del reparto.
- **Resultado esperado:** System.ArgumentOutOfRangeException; ParamName="matchId".
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `fbab344e-4d65-acdf-eede-c5d135378b6d`, duración `00:00:00.0000001`.

### PU-103. Rechazar identidad o dependencia de Match

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_InvalidIdentity_ReportsArgument(1,"matchId",System.ArgumentOutOfRangeException)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L200).
- **Datos:** `scenario=1; parameterName="matchId"; exceptionType=System.ArgumentOutOfRangeException`
- **Precondiciones:** matchId=-1.
- **Postcondiciones:** La construcción de Match se rechaza antes del reparto.
- **Resultado esperado:** System.ArgumentOutOfRangeException; ParamName="matchId".
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `7b465433-0d2e-f046-b094-f9d22d919f33`, duración `00:00:00.0000001`.

### PU-104. Rechazar identidad o dependencia de Match

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_InvalidIdentity_ReportsArgument(2,"playerIds",System.ArgumentNullException)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L200).
- **Datos:** `scenario=2; parameterName="playerIds"; exceptionType=System.ArgumentNullException`
- **Precondiciones:** playerIds=null.
- **Postcondiciones:** La construcción de Match se rechaza antes del reparto.
- **Resultado esperado:** System.ArgumentNullException; ParamName="playerIds".
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `d006b85f-a168-bc9d-137c-ba1a32ff0bbc`, duración `00:00:00.0000001`.

### PU-105. Rechazar participantes inválidos

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_InvalidPlayers_ReportsPlayerIds([1, -1, -1])`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L177).
- **Datos:** `ids=[1, -1, -1]`
- **Precondiciones:** ids=[1, -1, -1]; lista de fichas disponible.
- **Postcondiciones:** La construcción de Match se rechaza antes del reparto.
- **Resultado esperado:** ArgumentException; ParamName=playerIds.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `639ce96e-7262-7cdd-3a31-e999f01b7fcd`, duración `00:00:00.0000001`.

### PU-106. Rechazar participantes inválidos

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_InvalidPlayers_ReportsPlayerIds([0, 2])`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L177).
- **Datos:** `ids=[0, 2]`
- **Precondiciones:** ids=[0, 2]; lista de fichas disponible.
- **Postcondiciones:** La construcción de Match se rechaza antes del reparto.
- **Resultado esperado:** ArgumentException; ParamName=playerIds.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `77548a1c-686b-f88e-1b80-c1749721d3e9`, duración `00:00:00.0000001`.

### PU-107. Rechazar participantes inválidos

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_InvalidPlayers_ReportsPlayerIds([1, 1])`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L177).
- **Datos:** `ids=[1, 1]`
- **Precondiciones:** ids=[1, 1]; lista de fichas disponible.
- **Postcondiciones:** La construcción de Match se rechaza antes del reparto.
- **Resultado esperado:** ArgumentException; ParamName=playerIds.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `9215c864-34a3-652c-41c1-ba949019bb21`, duración `00:00:00.0000001`.

### PU-108. Rechazar participantes inválidos

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_InvalidPlayers_ReportsPlayerIds([1, 2, 3, 4, 5])`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L177).
- **Datos:** `ids=[1, 2, 3, 4, 5]`
- **Precondiciones:** ids=[1, 2, 3, 4, 5]; lista de fichas disponible.
- **Postcondiciones:** La construcción de Match se rechaza antes del reparto.
- **Resultado esperado:** ArgumentException; ParamName=playerIds.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ac3bbd29-ba90-ba11-9ff9-c34b631615dc`, duración `00:00:00.0000001`.

### PU-109. Rechazar participantes inválidos

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_InvalidPlayers_ReportsPlayerIds([1])`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L177).
- **Datos:** `ids=[1]`
- **Precondiciones:** ids=[1]; lista de fichas disponible.
- **Postcondiciones:** La construcción de Match se rechaza antes del reparto.
- **Resultado esperado:** ArgumentException; ParamName=playerIds.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `7c7aa2bd-9def-97fc-c6df-c69f391bf86b`, duración `00:00:00.0010000`.

### PU-110. Elegir salida sin dobles repartidos

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_NoDealtDoubles_SelectsHighestSumThenHighestValue`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L103).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** 4-5 y 3-6 son fichas máximas de las dos manos.
- **Postcondiciones:** Partida lista para salir.
- **Resultado esperado:** CurrentPlayerId=2; OpeningTileId corresponde a 3-6.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ca9455cb-7d9c-4db1-99b9-191d75f657a7`, duración `00:00:00.0000001`.

### PU-111. Verificar reparto exacto y estado inicial

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_OrderedDeck_PreservesExactHandsAndInitialState(2,7,14)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L45).
- **Datos:** `playerCount=2; handSize=7; stockCount=14`
- **Precondiciones:** 2 jugadores; 6-6 y 5-5 primero; mazo fijo.
- **Postcondiciones:** Manos corresponden al segmento de 7 fichas por jugador.
- **Resultado esperado:** Pozo=14; ronda 1; turno 0; versión 0; sale jugador 1 con 6-6; tablero vacío; InProgress.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `63335822-5856-06b7-99ac-f2748e9154a5`, duración `00:00:00.0010000`.

### PU-112. Verificar reparto exacto y estado inicial

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_OrderedDeck_PreservesExactHandsAndInitialState(3,5,13)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L45).
- **Datos:** `playerCount=3; handSize=5; stockCount=13`
- **Precondiciones:** 3 jugadores; 6-6 y 5-5 primero; mazo fijo.
- **Postcondiciones:** Manos corresponden al segmento de 5 fichas por jugador.
- **Resultado esperado:** Pozo=13; ronda 1; turno 0; versión 0; sale jugador 1 con 6-6; tablero vacío; InProgress.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `4bde9f7c-fdde-c6aa-5212-95d3f2a8a07c`, duración `00:00:00.0000001`.

### PU-113. Verificar reparto exacto y estado inicial

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Constructor_OrderedDeck_PreservesExactHandsAndInitialState(4,5,8)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L45).
- **Datos:** `playerCount=4; handSize=5; stockCount=8`
- **Precondiciones:** 4 jugadores; 6-6 y 5-5 primero; mazo fijo.
- **Postcondiciones:** Manos corresponden al segmento de 5 fichas por jugador.
- **Resultado esperado:** Pozo=8; ronda 1; turno 0; versión 0; sale jugador 1 con 6-6; tablero vacío; InProgress.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `6a7cd481-c563-9f12-663b-4fd876a3657f`, duración `00:00:00.0000001`.

### PU-114. Rechazar acción incompatible con pozo vacío

- **Clase:** `DominoAllFives.Server.Tests.MatchRoundTests`.
- **Caso ejecutable:** `Operation_EmptyStockWithIncompatibleAction_PreservesTurn("Draw",21,DrawNotAllowed)`.
- **Origen:** [MatchRoundTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRoundTests.cs#L260).
- **Datos:** `operation="Draw"; precedingActions=21; issue=DrawNotAllowed`
- **Precondiciones:** Escenario 109 tras 21 acciones; operación="Draw".
- **Postcondiciones:** Turno, versión y tamaño de mano conservados.
- **Resultado esperado:** Issue=DrawNotAllowed; StockCount=0.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f2f64fdb-96dc-f343-fd59-c2ee0c200806`, duración `00:00:00.0010000`.

### PU-115. Rechazar acción incompatible con pozo vacío

- **Clase:** `DominoAllFives.Server.Tests.MatchRoundTests`.
- **Caso ejecutable:** `Operation_EmptyStockWithIncompatibleAction_PreservesTurn("Pass",22,PassNotAllowed)`.
- **Origen:** [MatchRoundTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRoundTests.cs#L260).
- **Datos:** `operation="Pass"; precedingActions=22; issue=PassNotAllowed`
- **Precondiciones:** Escenario 109 tras 22 acciones; operación="Pass".
- **Postcondiciones:** Turno, versión y tamaño de mano conservados.
- **Resultado esperado:** Issue=PassNotAllowed; StockCount=0.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `cfadfa3b-1454-1452-0d1d-46ad0a3ff2ad`, duración `00:00:00.0000001`.

### PU-116. Resolver cierre por bloqueo

- **Clase:** `DominoAllFives.Server.Tests.MatchRoundTests`.
- **Caso ejecutable:** `Pass_BlockedRound_ResolvesWinnerOrTie(109,2,20)`.
- **Origen:** [MatchRoundTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRoundTests.cs#L196).
- **Datos:** `scenario=109; winnerId=2; awardedPoints=20`
- **Precondiciones:** Escenario 109: jugador 1 conserva 6-6 (12 puntos), jugador 2 conserva 3-3 (6 puntos); pozo vacío; un pase final pendiente.
- **Postcondiciones:** Se prepara la ronda 2 con un mazo generado y se incrementa una vez la versión.
- **Resultado esperado:** WinnerId=2; premio=20 por suma 18; marcadores de jugadores 1 y 2: 30 y 50; ambas manos no vacías.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `b3cf1873-93af-3ee4-f25c-030058ba3ce9`, duración `00:00:00.0020000`.

### PU-117. Resolver cierre por bloqueo

- **Clase:** `DominoAllFives.Server.Tests.MatchRoundTests`.
- **Caso ejecutable:** `Pass_BlockedRound_ResolvesWinnerOrTie(3951,null,0)`.
- **Origen:** [MatchRoundTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRoundTests.cs#L196).
- **Datos:** `scenario=3951; winnerId=null; awardedPoints=0`
- **Precondiciones:** Escenario 3951: cada jugador conserva 7 puntos en mano; pozo vacío; un pase final pendiente.
- **Postcondiciones:** Se prepara la ronda 2 con un mazo generado y se incrementa una vez la versión.
- **Resultado esperado:** WinnerId=null; premio=0; marcadores de jugadores 1 y 2: 30 y 15; ambas manos no vacías.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `726cfada-4ceb-f87f-ff33-8b37911e8abe`, duración `00:00:00.0010000`.

### PU-118. Resolver última ficha y redondear premio

- **Clase:** `DominoAllFives.Server.Tests.MatchRoundTests`.
- **Caso ejecutable:** `Play_LastTile_RoundsRemainingPipsAndStartsNextRound(0,12,1,0)`.
- **Origen:** [MatchRoundTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRoundTests.cs#L155).
- **Datos:** `scenario=0; precedingActions=12; remainingPips=1; awardedPoints=0`
- **Precondiciones:** Escenario 0; 12 acciones previas; una jugada final pendiente.
- **Postcondiciones:** Mano ganadora vacía en resumen; ronda 2; turno 0; versión +1; tablero nuevo; pozo 14.
- **Resultado esperado:** Pips restantes=1; premio=0; marcador anterior más premio; LastPlay de ronda 1 con RoundPoints=0.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f37245c8-33a8-eba6-1e6e-dd0d74ff5c7b`, duración `00:00:00.0020000`.

### PU-119. Resolver última ficha y redondear premio

- **Clase:** `DominoAllFives.Server.Tests.MatchRoundTests`.
- **Caso ejecutable:** `Play_LastTile_RoundsRemainingPipsAndStartsNextRound(1,19,20,20)`.
- **Origen:** [MatchRoundTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRoundTests.cs#L155).
- **Datos:** `scenario=1; precedingActions=19; remainingPips=20; awardedPoints=20`
- **Precondiciones:** Escenario 1; 19 acciones previas; una jugada final pendiente.
- **Postcondiciones:** Mano ganadora vacía en resumen; ronda 2; turno 0; versión +1; tablero nuevo; pozo 14.
- **Resultado esperado:** Pips restantes=20; premio=20; marcador anterior más premio; LastPlay de ronda 1 con RoundPoints=20.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `3a1f2421-5f54-5330-b9f0-62e729af917e`, duración `00:00:00.0000001`.

### PU-120. Resolver última ficha y redondear premio

- **Clase:** `DominoAllFives.Server.Tests.MatchRoundTests`.
- **Caso ejecutable:** `Play_LastTile_RoundsRemainingPipsAndStartsNextRound(10,18,4,5)`.
- **Origen:** [MatchRoundTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRoundTests.cs#L155).
- **Datos:** `scenario=10; precedingActions=18; remainingPips=4; awardedPoints=5`
- **Precondiciones:** Escenario 10; 18 acciones previas; una jugada final pendiente.
- **Postcondiciones:** Mano ganadora vacía en resumen; ronda 2; turno 0; versión +1; tablero nuevo; pozo 14.
- **Resultado esperado:** Pips restantes=4; premio=5; marcador anterior más premio; LastPlay de ronda 1 con RoundPoints=5.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `6b371d7f-0401-e1e9-340d-0384f1085b6a`, duración `00:00:00.0000001`.

### PU-121. Resolver última ficha y redondear premio

- **Clase:** `DominoAllFives.Server.Tests.MatchRoundTests`.
- **Caso ejecutable:** `Play_LastTile_RoundsRemainingPipsAndStartsNextRound(2,13,53,55)`.
- **Origen:** [MatchRoundTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRoundTests.cs#L155).
- **Datos:** `scenario=2; precedingActions=13; remainingPips=53; awardedPoints=55`
- **Precondiciones:** Escenario 2; 13 acciones previas; una jugada final pendiente.
- **Postcondiciones:** Mano ganadora vacía en resumen; ronda 2; turno 0; versión +1; tablero nuevo; pozo 14.
- **Resultado esperado:** Pips restantes=53; premio=55; marcador anterior más premio; LastPlay de ronda 1 con RoundPoints=55.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a428c7e5-82ab-75d3-2307-1cb67eb1afbd`, duración `00:00:00.0000001`.

### PU-122. Resolver última ficha y redondear premio

- **Clase:** `DominoAllFives.Server.Tests.MatchRoundTests`.
- **Caso ejecutable:** `Play_LastTile_RoundsRemainingPipsAndStartsNextRound(6,12,7,5)`.
- **Origen:** [MatchRoundTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRoundTests.cs#L155).
- **Datos:** `scenario=6; precedingActions=12; remainingPips=7; awardedPoints=5`
- **Precondiciones:** Escenario 6; 12 acciones previas; una jugada final pendiente.
- **Postcondiciones:** Mano ganadora vacía en resumen; ronda 2; turno 0; versión +1; tablero nuevo; pozo 14.
- **Resultado esperado:** Pips restantes=7; premio=5; marcador anterior más premio; LastPlay de ronda 1 con RoundPoints=5.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `613a8043-6631-f94f-f72d-59438706a7dd`, duración `00:00:00.0000001`.

### PU-123. Terminar por premio de ronda

- **Clase:** `DominoAllFives.Server.Tests.MatchRoundTests`.
- **Caso ejecutable:** `Play_RoundAwardReachesTarget_CompletesWithoutDealingAgain`.
- **Origen:** [MatchRoundTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRoundTests.cs#L235).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Escenario 2 tras 13 acciones; objetivo 100; jugador 1 con 45 puntos.
- **Postcondiciones:** Completed; jugador actual null; permanece ronda 1; no se reparte otra ronda.
- **Resultado esperado:** Puntos=100; premio y RoundPoints=55; versión 14; permanece ronda 1 con la mano ganadora vacía.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `d1066c96-6675-4a49-2191-7b8a9111b6c7`, duración `00:00:00.0000001`.

### PU-124. Caracterizar objetivo y última ficha simultáneos

- **Clase:** `DominoAllFives.Server.Tests.MatchRoundTests`.
- **Caso ejecutable:** `Play_TargetReachedOnLastTile_CompletesBeforeRoundResolution`.
- **Origen:** [MatchRoundTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRoundTests.cs#L303).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Escenario 9 tras 14 acciones; puntos iniciales ajustados a 85; objetivo 100.
- **Postcondiciones:** Completed; mano vacía; ronda 1; sin nuevo reparto.
- **Resultado esperado:** Puntos=100; premio de jugada=15; RoundPoints=0; LastRound=null; versión 15. Precedencia actual pendiente de contraste con reglamento.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `5c4bc66f-034c-9ea8-b232-dc1d80f0f720`, duración `00:00:00.0010000`.

### PU-125. Conservar código de rechazo de negocio

- **Clase:** `DominoAllFives.Server.Tests.MatchRuleExceptionTests`.
- **Caso ejecutable:** `Constructor_DefinedIssue_PreservesIssue(InvalidPlacement)`.
- **Origen:** [MatchRuleExceptionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRuleExceptionTests.cs#L13).
- **Datos:** `issue=InvalidPlacement`
- **Precondiciones:** Valor definido del enum de la excepción: InvalidPlacement.
- **Postcondiciones:** Excepción construida con Issue inmutable.
- **Resultado esperado:** Issue igual a InvalidPlacement.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f8de07f4-fce3-d800-4e27-d8c506a2226c`, duración `00:00:00.0000001`.

### PU-126. Conservar código de rechazo de negocio

- **Clase:** `DominoAllFives.Server.Tests.MatchRuleExceptionTests`.
- **Caso ejecutable:** `Constructor_DefinedIssue_PreservesIssue(MatchNotFound)`.
- **Origen:** [MatchRuleExceptionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRuleExceptionTests.cs#L13).
- **Datos:** `issue=MatchNotFound`
- **Precondiciones:** Valor definido del enum de la excepción: MatchNotFound.
- **Postcondiciones:** Excepción construida con Issue inmutable.
- **Resultado esperado:** Issue igual a MatchNotFound.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `4e46721a-1d53-62f7-a28b-4246da5eae04`, duración `00:00:00.0000001`.

### PU-127. Conservar código de rechazo de negocio

- **Clase:** `DominoAllFives.Server.Tests.MatchRuleExceptionTests`.
- **Caso ejecutable:** `Constructor_DefinedIssue_PreservesIssue(StaleVersion)`.
- **Origen:** [MatchRuleExceptionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRuleExceptionTests.cs#L13).
- **Datos:** `issue=StaleVersion`
- **Precondiciones:** Valor definido del enum de la excepción: StaleVersion.
- **Postcondiciones:** Excepción construida con Issue inmutable.
- **Resultado esperado:** Issue igual a StaleVersion.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `007ee50f-a803-6cb9-5ff5-9a70afd17f26`, duración `00:00:00.0000001`.

### PU-128. Rechazar código de negocio indefinido

- **Clase:** `DominoAllFives.Server.Tests.MatchRuleExceptionTests`.
- **Caso ejecutable:** `Constructor_UndefinedIssue_ThrowsArgumentOutOfRangeException`.
- **Origen:** [MatchRuleExceptionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRuleExceptionTests.cs#L23).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Enum convertido desde int.MaxValue.
- **Postcondiciones:** No se construye una excepción de negocio válida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `4353846e-1af7-0868-58ca-e74f0de8bb46`, duración `00:00:00.0000001`.

### PU-129. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Cancel",PlayerNotInMatch)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Cancel"; issue=PlayerNotInMatch`
- **Precondiciones:** playerId=99, ajeno a la partida; operación="Cancel"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=PlayerNotInMatch.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `6964b4c6-250c-bdaa-3376-86c28e8887bf`, duración `00:00:00.0000001`.

### PU-130. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Draw",DrawNotAllowed)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Draw"; issue=DrawNotAllowed`
- **Precondiciones:** Mano con jugada disponible; operación="Draw"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=DrawNotAllowed.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8f75ff1e-0069-1adc-59df-0ca68aead55a`, duración `00:00:00.0000001`.

### PU-131. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Draw",MatchNotInProgress)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Draw"; issue=MatchNotInProgress`
- **Precondiciones:** Partida cancelada previamente; operación="Draw"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=MatchNotInProgress.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `760afb82-f084-ec1d-be04-fd3eee6afd5a`, duración `00:00:00.0000001`.

### PU-132. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Draw",NotPlayersTurn)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Draw"; issue=NotPlayersTurn`
- **Precondiciones:** playerId=2 cuando corresponde al jugador 1; operación="Draw"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=NotPlayersTurn.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `d1491a2c-630f-050d-abf9-fd57b0533c38`, duración `00:00:00.0000001`.

### PU-133. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Draw",PlayerNotInMatch)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Draw"; issue=PlayerNotInMatch`
- **Precondiciones:** playerId=99, ajeno a la partida; operación="Draw"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=PlayerNotInMatch.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `5bd28bc8-f1f7-38f1-ab57-fe14f9bfd7b5`, duración `00:00:00.0000001`.

### PU-134. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Draw",StaleVersion)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Draw"; issue=StaleVersion`
- **Precondiciones:** Versión solicitada anterior a la versión actual; operación="Draw"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=StaleVersion.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `11c1b05f-a814-a4d6-2b59-fa8b8a6e8774`, duración `00:00:00.0000001`.

### PU-135. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Pass",MatchNotInProgress)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Pass"; issue=MatchNotInProgress`
- **Precondiciones:** Partida cancelada previamente; operación="Pass"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=MatchNotInProgress.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `1f1c1ab4-0c92-f268-a0f7-828fcd7a430d`, duración `00:00:00.0000001`.

### PU-136. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Pass",NotPlayersTurn)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Pass"; issue=NotPlayersTurn`
- **Precondiciones:** playerId=2 cuando corresponde al jugador 1; operación="Pass"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=NotPlayersTurn.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `dd0941ea-b04b-c7a4-fa49-4d9910d6c04b`, duración `00:00:00.0000001`.

### PU-137. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Pass",PassNotAllowed)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Pass"; issue=PassNotAllowed`
- **Precondiciones:** Pozo todavía disponible; operación="Pass"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=PassNotAllowed.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `769c6e53-af1e-ac8a-9d00-89522404fb07`, duración `00:00:00.0000001`.

### PU-138. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Pass",PlayerNotInMatch)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Pass"; issue=PlayerNotInMatch`
- **Precondiciones:** playerId=99, ajeno a la partida; operación="Pass"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=PlayerNotInMatch.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `6bf2ce60-b45e-941a-073e-36c8472c2793`, duración `00:00:00.0000001`.

### PU-139. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Pass",StaleVersion)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Pass"; issue=StaleVersion`
- **Precondiciones:** Versión solicitada anterior a la versión actual; operación="Pass"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=StaleVersion.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `551d3c17-8b0b-6d70-25ef-e87e055cbeac`, duración `00:00:00.0000001`.

### PU-140. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Play",InvalidPlacement)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Play"; issue=InvalidPlacement`
- **Precondiciones:** Extremo convertido desde 99; operación="Play"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=InvalidPlacement.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `3c84d398-d8e8-492e-55f8-02a802b5c2e0`, duración `00:00:00.0000001`.

### PU-141. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Play",MatchNotInProgress)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Play"; issue=MatchNotInProgress`
- **Precondiciones:** Partida cancelada previamente; operación="Play"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=MatchNotInProgress.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `faf6d39e-e7e0-2d31-f44c-2d4fb5efd88e`, duración `00:00:00.0000001`.

### PU-142. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Play",NotPlayersTurn)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Play"; issue=NotPlayersTurn`
- **Precondiciones:** playerId=2 cuando corresponde al jugador 1; operación="Play"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=NotPlayersTurn.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `71793d68-828d-5cfb-e655-73833655627a`, duración `00:00:00.0000001`.

### PU-143. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Play",OpeningTileRequired)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Play"; issue=OpeningTileRequired`
- **Precondiciones:** Se solicita la segunda ficha de la mano en lugar de la salida obligatoria; operación="Play"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=OpeningTileRequired.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `7506d26d-c032-62bf-d1a6-28e809987cfb`, duración `00:00:00.0000001`.

### PU-144. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Play",PlayerNotInMatch)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Play"; issue=PlayerNotInMatch`
- **Precondiciones:** playerId=99, ajeno a la partida; operación="Play"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=PlayerNotInMatch.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `bd6f195c-1ee3-ea97-791e-f4e5f5aaa675`, duración `00:00:00.0010000`.

### PU-145. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Play",StaleVersion)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Play"; issue=StaleVersion`
- **Precondiciones:** Versión solicitada anterior a la versión actual; operación="Play"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=StaleVersion.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `accc76cb-15e0-fd6a-5713-ce967400b570`, duración `00:00:00.0000001`.

### PU-146. Rechazar operación inválida de partida

- **Clase:** `DominoAllFives.Server.Tests.MatchTurnTests`.
- **Caso ejecutable:** `Operation_InvalidContext_PreservesState("Play",TileNotOwned)`.
- **Origen:** [MatchTurnTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchTurnTests.cs#L28).
- **Datos:** `operation="Play"; issue=TileNotOwned`
- **Precondiciones:** TileId=99, ausente de la mano; operación="Play"; mazo fijo.
- **Postcondiciones:** Se conservan versión, fase, turno, ronda, pozo, tablero, resultados, fichas y puntos.
- **Resultado esperado:** MatchRuleException con Issue=TileNotOwned.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `bba2997e-b6c2-d2f2-87fe-9bfa8a46ef01`, duración `00:00:00.0000001`.

### PU-147. Rechazar contraseña vacía para hashing

- **Clase:** `DominoAllFives.Server.Tests.PasswordHasherTests`.
- **Caso ejecutable:** `HashPassword_BlankPassword_ThrowsArgumentException("   ")`.
- **Origen:** [PasswordHasherTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PasswordHasherTests.cs#L62).
- **Datos:** `password="   "`
- **Precondiciones:** password="   "; dato ficticio.
- **Postcondiciones:** No se genera hash válido.
- **Resultado esperado:** ArgumentException.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a122e8b2-13ae-69c9-38ca-a790c08050b5`, duración `00:00:00.0000001`.

### PU-148. Rechazar contraseña vacía para hashing

- **Clase:** `DominoAllFives.Server.Tests.PasswordHasherTests`.
- **Caso ejecutable:** `HashPassword_BlankPassword_ThrowsArgumentException("")`.
- **Origen:** [PasswordHasherTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PasswordHasherTests.cs#L62).
- **Datos:** `password=""`
- **Precondiciones:** password=""; dato ficticio.
- **Postcondiciones:** No se genera hash válido.
- **Resultado esperado:** ArgumentException.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `98634423-2f0e-5c02-5dbb-e807252d366e`, duración `00:00:00.0000001`.

### PU-149. Rechazar contraseña null para hashing

- **Clase:** `DominoAllFives.Server.Tests.PasswordHasherTests`.
- **Caso ejecutable:** `HashPassword_NullPassword_ThrowsArgumentNullException`.
- **Origen:** [PasswordHasherTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PasswordHasherTests.cs#L50).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Contraseña null.
- **Postcondiciones:** No se genera hash válido.
- **Resultado esperado:** ArgumentNullException.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `e6718ac6-95a2-c64b-4916-44604afc83f7`, duración `00:00:00.0000001`.

### PU-150. Rechazar contraseña distinta

- **Clase:** `DominoAllFives.Server.Tests.PasswordHasherTests`.
- **Caso ejecutable:** `VerifyPassword_DifferentPassword_ReturnsFalse`.
- **Origen:** [PasswordHasherTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PasswordHasherTests.cs#L22).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Hash de contraseña ficticia; verificación con otra contraseña ficticia.
- **Postcondiciones:** Hash evaluado en memoria.
- **Resultado esperado:** false.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `17ca7770-1aa0-a8de-a4fb-d152d4cfd7b4`, duración `00:00:00.4220000`.

### PU-151. Rechazar formato de hash inválido

- **Clase:** `DominoAllFives.Server.Tests.PasswordHasherTests`.
- **Caso ejecutable:** `VerifyPassword_InvalidStoredHash_ReturnsFalse("   ")`.
- **Origen:** [PasswordHasherTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PasswordHasherTests.cs#L39).
- **Datos:** `storedHash="   "`
- **Precondiciones:** storedHash="   "; datos sintéticos.
- **Postcondiciones:** Verificación rechazada sin excepción técnica.
- **Resultado esperado:** false.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `0996f5b9-00f9-9fe5-ac66-3641e4416505`, duración `00:00:00.0000001`.

### PU-152. Rechazar formato de hash inválido

- **Clase:** `DominoAllFives.Server.Tests.PasswordHasherTests`.
- **Caso ejecutable:** `VerifyPassword_InvalidStoredHash_ReturnsFalse("")`.
- **Origen:** [PasswordHasherTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PasswordHasherTests.cs#L39).
- **Datos:** `storedHash=""`
- **Precondiciones:** storedHash=""; datos sintéticos.
- **Postcondiciones:** Verificación rechazada sin excepción técnica.
- **Resultado esperado:** false.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ee951c59-be9f-aa56-2819-483a14f5ac57`, duración `00:00:00.0000001`.

### PU-153. Rechazar formato de hash inválido

- **Clase:** `DominoAllFives.Server.Tests.PasswordHasherTests`.
- **Caso ejecutable:** `VerifyPassword_InvalidStoredHash_ReturnsFalse("invalid")`.
- **Origen:** [PasswordHasherTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PasswordHasherTests.cs#L39).
- **Datos:** `storedHash="invalid"`
- **Precondiciones:** storedHash="invalid"; datos sintéticos.
- **Postcondiciones:** Verificación rechazada sin excepción técnica.
- **Resultado esperado:** false.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ad3f5501-4c4f-e798-e2bb-345ed9b477e5`, duración `00:00:00.0000001`.

### PU-154. Rechazar formato de hash inválido

- **Clase:** `DominoAllFives.Server.Tests.PasswordHasherTests`.
- **Caso ejecutable:** `VerifyPassword_InvalidStoredHash_ReturnsFalse("OTHER$100000$c2FsdA==$aGFzaA==")`.
- **Origen:** [PasswordHasherTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PasswordHasherTests.cs#L39).
- **Datos:** `storedHash="OTHER$100000$c2FsdA==$aGFzaA=="`
- **Precondiciones:** storedHash="OTHER$100000$c2FsdA==$aGFzaA=="; datos sintéticos.
- **Postcondiciones:** Verificación rechazada sin excepción técnica.
- **Resultado esperado:** false.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `fd40f188-f20e-dbe4-9001-d639ab514ba2`, duración `00:00:00.0000001`.

### PU-155. Rechazar formato de hash inválido

- **Clase:** `DominoAllFives.Server.Tests.PasswordHasherTests`.
- **Caso ejecutable:** `VerifyPassword_InvalidStoredHash_ReturnsFalse("PBKDF2-SHA256$100000$invalid$aGFzaA==")`.
- **Origen:** [PasswordHasherTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PasswordHasherTests.cs#L39).
- **Datos:** `storedHash="PBKDF2-SHA256$100000$invalid$aGFzaA=="`
- **Precondiciones:** storedHash="PBKDF2-SHA256$100000$invalid$aGFzaA=="; datos sintéticos.
- **Postcondiciones:** Verificación rechazada sin excepción técnica.
- **Resultado esperado:** false.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `c7c817da-8190-c750-6750-ea73cf406f5b`, duración `00:00:00.0000001`.

### PU-156. Rechazar formato de hash inválido

- **Clase:** `DominoAllFives.Server.Tests.PasswordHasherTests`.
- **Caso ejecutable:** `VerifyPassword_InvalidStoredHash_ReturnsFalse("PBKDF2-SHA256$invalid$c2FsdA==$aGFzaA==")`.
- **Origen:** [PasswordHasherTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PasswordHasherTests.cs#L39).
- **Datos:** `storedHash="PBKDF2-SHA256$invalid$c2FsdA==$aGFzaA=="`
- **Precondiciones:** storedHash="PBKDF2-SHA256$invalid$c2FsdA==$aGFzaA=="; datos sintéticos.
- **Postcondiciones:** Verificación rechazada sin excepción técnica.
- **Resultado esperado:** false.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `30da429b-25c0-f51a-fe26-04aa4ccb1055`, duración `00:00:00.0000001`.

### PU-157. Rechazar formato de hash inválido

- **Clase:** `DominoAllFives.Server.Tests.PasswordHasherTests`.
- **Caso ejecutable:** `VerifyPassword_InvalidStoredHash_ReturnsFalse(null)`.
- **Origen:** [PasswordHasherTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PasswordHasherTests.cs#L39).
- **Datos:** `storedHash=null`
- **Precondiciones:** storedHash=null; datos sintéticos.
- **Postcondiciones:** Verificación rechazada sin excepción técnica.
- **Resultado esperado:** false.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `b8df5d91-fca5-595a-c9ac-4f0ef5cebddf`, duración `00:00:00.0000001`.

### PU-158. Validar contraseña coincidente

- **Clase:** `DominoAllFives.Server.Tests.PasswordHasherTests`.
- **Caso ejecutable:** `VerifyPassword_MatchingPassword_ReturnsTrue`.
- **Origen:** [PasswordHasherTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PasswordHasherTests.cs#L11).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Hash recién generado de contraseña ficticia.
- **Postcondiciones:** Hash evaluado en memoria.
- **Resultado esperado:** true.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `05164f33-ddc4-7c88-fe4d-fa9cd3018af5`, duración `00:00:00.3800000`.

### PU-159. Rechazar estado de acceso null

- **Clase:** `DominoAllFives.Server.Tests.PlayerAccountTests`.
- **Caso ejecutable:** `FromStoredAccount_NullAccessStatus_ThrowsArgumentNullException`.
- **Origen:** [PlayerAccountTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayerAccountTests.cs#L37).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Identidad válida; accessStatus null.
- **Postcondiciones:** Cuenta no construida.
- **Resultado esperado:** ArgumentNullException.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `b61e1b04-09bd-8fae-7387-15446c28928f`, duración `00:00:00.0000001`.

### PU-160. Construir identidad de cuenta

- **Clase:** `DominoAllFives.Server.Tests.PlayerAccountTests`.
- **Caso ejecutable:** `FromStoredAccount_ValidValues_PreservesAccountIdentity`.
- **Origen:** [PlayerAccountTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayerAccountTests.cs#L12).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** ID 7; nombre player; idioma es-MX; estado de acceso válido.
- **Postcondiciones:** Cuenta creada.
- **Resultado esperado:** Conserva ID, nombre, idioma y referencia al estado.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `0f39fdbe-fd9f-6731-cdf9-a3bd930864ce`, duración `00:00:00.0000001`.

### PU-161. Rechazar idioma demasiado largo

- **Clase:** `DominoAllFives.Server.Tests.PlayerAccountTests`.
- **Caso ejecutable:** `SetPreferredLanguage_ExcessiveLength_ThrowsArgumentException`.
- **Origen:** [PlayerAccountTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayerAccountTests.cs#L63).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Cuenta válida; valor language-id.
- **Postcondiciones:** Asignación rechazada.
- **Resultado esperado:** ArgumentException.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `91a4a6df-112b-df70-3d22-d2a3298c2734`, duración `00:00:00.0020000`.

### PU-162. Rechazar idioma null

- **Clase:** `DominoAllFives.Server.Tests.PlayerAccountTests`.
- **Caso ejecutable:** `SetPreferredLanguage_NullLanguage_ThrowsArgumentNullException`.
- **Origen:** [PlayerAccountTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayerAccountTests.cs#L52).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Cuenta válida.
- **Postcondiciones:** Asignación rechazada.
- **Resultado esperado:** ArgumentNullException.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a0edec94-056c-3a70-e3a0-b41bccd85ba0`, duración `00:00:00.0000001`.

### PU-163. Rechazar clave de sesión vacía

- **Clase:** `DominoAllFives.Server.Tests.PlayerAccountTests`.
- **Caso ejecutable:** `SetSessionKey_BlankKey_ThrowsArgumentException("   ")`.
- **Origen:** [PlayerAccountTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayerAccountTests.cs#L86).
- **Datos:** `sessionKey="   "`
- **Precondiciones:** Cuenta válida; sessionKey="   "; dato ficticio.
- **Postcondiciones:** Asignación rechazada.
- **Resultado esperado:** ArgumentException.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `216041ac-3262-091f-4910-9834252906c5`, duración `00:00:00.0000001`.

### PU-164. Rechazar clave de sesión vacía

- **Clase:** `DominoAllFives.Server.Tests.PlayerAccountTests`.
- **Caso ejecutable:** `SetSessionKey_BlankKey_ThrowsArgumentException("")`.
- **Origen:** [PlayerAccountTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayerAccountTests.cs#L86).
- **Datos:** `sessionKey=""`
- **Precondiciones:** Cuenta válida; sessionKey=""; dato ficticio.
- **Postcondiciones:** Asignación rechazada.
- **Resultado esperado:** ArgumentException.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `76626489-c6ca-0e46-6fd7-f8a56028714a`, duración `00:00:00.0000001`.

### PU-165. Rechazar clave de sesión null

- **Clase:** `DominoAllFives.Server.Tests.PlayerAccountTests`.
- **Caso ejecutable:** `SetSessionKey_NullKey_ThrowsArgumentNullException`.
- **Origen:** [PlayerAccountTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayerAccountTests.cs#L74).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Cuenta válida.
- **Postcondiciones:** Asignación rechazada.
- **Resultado esperado:** ArgumentNullException.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `467499b3-b55d-7e5d-e733-a9980a93233a`, duración `00:00:00.0000001`.

### PU-166. Conservar clave asignada

- **Clase:** `DominoAllFives.Server.Tests.PlayerAccountTests`.
- **Caso ejecutable:** `SetSessionKey_ValidKey_PreservesKey`.
- **Origen:** [PlayerAccountTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayerAccountTests.cs#L97).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Cuenta válida; clave ficticia session-key.
- **Postcondiciones:** Clave asignada.
- **Resultado esperado:** SessionKey igual al valor de prueba.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `564fe85e-2a41-f41a-68fb-6d2c5762fe26`, duración `00:00:00.0000001`.

### PU-167. Rechazar contexto del repositorio null

- **Clase:** `DominoAllFives.Server.Tests.PlayerRepositoryTests`.
- **Caso ejecutable:** `Constructor_NullContext_ThrowsArgumentNullException`.
- **Origen:** [PlayerRepositoryTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayerRepositoryTests.cs#L12).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** PlayerRepository recibe contexto null; no se abre conexión.
- **Postcondiciones:** Repositorio no construido.
- **Resultado esperado:** ArgumentNullException.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `879a151f-277e-c1e2-cd81-6d447eb82519`, duración `00:00:00.0000001`.

### PU-168. Proteger explicación de puntuación

- **Clase:** `DominoAllFives.Server.Tests.PlayScoreTests`.
- **Caso ejecutable:** `CreateView_ChangedBreakdown_DoesNotMutateAuthoritativeValues`.
- **Origen:** [PlayScoreTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoreTests.cs#L149).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Jugada realizada; vista creada; se vacían EndValues y se cambia FirstValue en copia.
- **Postcondiciones:** Estado autorizado conservado.
- **Resultado esperado:** EndValues del dominio contiene 12; ficha conserva 6; puntos de jugada 0.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a8c104dc-92d5-2854-0c1d-ec6114cf73d3`, duración `00:00:00.0020000`.

### PU-169. Conservar explicación durante robo

- **Clase:** `DominoAllFives.Server.Tests.PlayScoreTests`.
- **Caso ejecutable:** `Draw_AfterPlacement_PreservesLastPlayExplanation`.
- **Origen:** [PlayScoreTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoreTests.cs#L170).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** 6-6 colocada; siguiente jugador sin jugada; LastPlay capturado.
- **Postcondiciones:** Robo realizado.
- **Resultado esperado:** LastPlay conserva la misma referencia.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `16cbeb2f-d56e-dcc5-25c8-79cd87564267`, duración `00:00:00.0010000`.

### PU-170. Explicar puntuación de jugada morada

- **Clase:** `DominoAllFives.Server.Tests.PlayScoreTests`.
- **Caso ejecutable:** `Play_PurpleBlock_RecordsScoringTurnInsteadOfNextTurn`.
- **Origen:** [PlayScoreTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoreTests.cs#L116).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Secuencia fija con 6-6, 0-6 y 1-6; jugar 0-3 morada.
- **Postcondiciones:** Explicación conserva el turno de la jugada; vista representa el turno siguiente.
- **Resultado esperado:** Extremo bloqueado explicado=Right; valores 3 y 12; premio 15; Right ya no bloqueado en vista siguiente.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `01223b16-64ad-1830-19eb-0c391b453f2c`, duración `00:00:00.0040000`.

### PU-171. Conservar premio rojo en proyección

- **Clase:** `DominoAllFives.Server.Tests.PlayScoreTests`.
- **Caso ejecutable:** `Play_RedWithOpeningDouble_ReportsExactAwardAndSurvivesContractMapping`.
- **Origen:** [PlayScoreTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoreTests.cs#L83).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Secuencia fija; 6-6 inicial aún aporta; 4-5 roja pendiente.
- **Postcondiciones:** Premio de dominio y explicación contractual coinciden.
- **Resultado esperado:** Valores 3,5,12; total 20; doble inicial incluido; multiplicador 2; premio y aumento 40; cero extremos bloqueados.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `365f02ee-866a-61ff-3ede-3d55e43e3ce9`, duración `00:00:00.0010000`.

### PU-172. Rechazar almacenamiento null

- **Clase:** `DominoAllFives.Server.Tests.RankingControllerTests`.
- **Caso ejecutable:** `Constructor_NullStorage_ThrowsArgumentNullException`.
- **Origen:** [RankingControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RankingControllerTests.cs#L31).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** RankingController recibe storage null.
- **Postcondiciones:** Controller no construido.
- **Resultado esperado:** ArgumentNullException.
- **Referencia funcional:** HU-CU-24.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f6f90032-5807-db6d-be74-d49e4dda4d90`, duración `00:00:00.0000001`.

### PU-173. Construir ranking vacío

- **Clase:** `DominoAllFives.Server.Tests.RankingControllerTests`.
- **Caso ejecutable:** `FromOrderedEntries_EmptyRanking_PreservesAbsentPosition`.
- **Origen:** [RankingControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RankingControllerTests.cs#L65).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Lista vacía y posición cero.
- **Postcondiciones:** Snapshot construido.
- **Resultado esperado:** Cero entradas y posición actual 0.
- **Referencia funcional:** HU-CU-24.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `5e8db97b-e231-4107-6503-c89f525df9c0`, duración `00:00:00.0010000`.

### PU-174. Rechazar colección de ranking null

- **Clase:** `DominoAllFives.Server.Tests.RankingControllerTests`.
- **Caso ejecutable:** `FromOrderedEntries_NullEntries_ThrowsArgumentNullException`.
- **Origen:** [RankingControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RankingControllerTests.cs#L91).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** entries null; posición 0.
- **Postcondiciones:** Ranking no construido.
- **Resultado esperado:** ArgumentNullException.
- **Referencia funcional:** HU-CU-24.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `43874eb9-f1f8-493e-5d8a-fa9ea3a4ad7a`, duración `00:00:00.0000001`.

### PU-175. Conservar snapshot de ranking

- **Clase:** `DominoAllFives.Server.Tests.RankingControllerTests`.
- **Caso ejecutable:** `FromOrderedEntries_SourceChanges_PreservesSnapshot`.
- **Origen:** [RankingControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RankingControllerTests.cs#L77).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Ranking con una entrada; se vacía lista de origen.
- **Postcondiciones:** Snapshot conserva su entrada.
- **Resultado esperado:** TopPlayers contiene la entrada original.
- **Referencia funcional:** HU-CU-24.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `71e901b1-aca8-ac71-460d-efdacece2f93`, duración `00:00:00.0000001`.

### PU-176. Rechazar imagen null de ranking

- **Clase:** `DominoAllFives.Server.Tests.RankingControllerTests`.
- **Caso ejecutable:** `FromRankedPlayer_NullPicture_ThrowsArgumentNullException`.
- **Origen:** [RankingControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RankingControllerTests.cs#L54).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Rango 1; nombre y victorias válidos; imagen null.
- **Postcondiciones:** Entrada no construida.
- **Resultado esperado:** ArgumentNullException.
- **Referencia funcional:** HU-CU-24.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `08d9ca55-10a4-2905-4184-8b1bf93ac6f5`, duración `00:00:00.0000001`.

### PU-177. Construir entrada de ranking

- **Clase:** `DominoAllFives.Server.Tests.RankingControllerTests`.
- **Caso ejecutable:** `FromRankedPlayer_ValidEntry_PreservesServerValues`.
- **Origen:** [RankingControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RankingControllerTests.cs#L42).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Rango 2; nombre Player; 5 victorias; imagen vacía válida.
- **Postcondiciones:** Entrada creada.
- **Resultado esperado:** Conserva rango, nombre, victorias y referencia de imagen.
- **Referencia funcional:** HU-CU-24.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `707ad8a8-6b1f-dfdc-1879-74a730b01950`, duración `00:00:00.0000001`.

### PU-178. Rechazar ID de ranking inválido

- **Clase:** `DominoAllFives.Server.Tests.RankingControllerTests`.
- **Caso ejecutable:** `GetWinsRankingPositionById_InvalidId_RejectsWithoutOpeningDatabase(-1)`.
- **Origen:** [RankingControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RankingControllerTests.cs#L17).
- **Datos:** `playerId=-1`
- **Precondiciones:** playerId=-1; storage con NullLogger.
- **Postcondiciones:** Rechazo previo a consulta persistida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** HU-CU-24.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `d960f8af-77ab-1505-bb22-eb6dd8393dd0`, duración `00:00:00.0000001`.

### PU-179. Rechazar ID de ranking inválido

- **Clase:** `DominoAllFives.Server.Tests.RankingControllerTests`.
- **Caso ejecutable:** `GetWinsRankingPositionById_InvalidId_RejectsWithoutOpeningDatabase(0)`.
- **Origen:** [RankingControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RankingControllerTests.cs#L17).
- **Datos:** `playerId=0`
- **Precondiciones:** playerId=0; storage con NullLogger.
- **Postcondiciones:** Rechazo previo a consulta persistida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** HU-CU-24.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `57acbe82-5094-e4a2-c4d1-ab3ed1da34b0`, duración `00:00:00.0020000`.

### PU-180. Rechazar ID de ranking inválido

- **Clase:** `DominoAllFives.Server.Tests.RankingControllerTests`.
- **Caso ejecutable:** `GetWinsRankingPositionById_InvalidId_RejectsWithoutOpeningDatabase(int.MinValue)`.
- **Origen:** [RankingControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RankingControllerTests.cs#L17).
- **Datos:** `playerId=int.MinValue`
- **Precondiciones:** playerId=int.MinValue; storage con NullLogger.
- **Postcondiciones:** Rechazo previo a consulta persistida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** HU-CU-24.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `cc996a8a-15b4-1520-3871-734efe2fc244`, duración `00:00:00.0000001`.

### PU-181. Verificar serialización de credenciales

- **Clase:** `DominoAllFives.Server.Tests.SessionContractTests`.
- **Caso ejecutable:** `Serialize_Credentials_PreservesPublishedContract`.
- **Origen:** [SessionContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/SessionContractTests.cs#L29).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Identificador y contraseña ficticios con espacios; MemoryStream.
- **Postcondiciones:** Contrato escrito y reconstruido en memoria.
- **Resultado esperado:** Nombre Credentials; namespace de contratos Domain; identificador player; contraseña con espacios conservados.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `beed2c63-25fd-b149-c80f-a336266a99fe`, duración `00:00:00.0020000`.

### PU-182. Verificar identidad publicada de contrato

- **Clase:** `DominoAllFives.Server.Tests.SessionContractTests`.
- **Caso ejecutable:** `ServiceContract_SessionAccount_PreservesPublishedIdentity`.
- **Origen:** [SessionContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/SessionContractTests.cs#L15).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** Reflexión sobre ISessionService.
- **Postcondiciones:** Atributo leído en memoria.
- **Resultado esperado:** Name=ISessionAccount; Namespace=urn:domino-all-fives:services.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `39783f60-e587-8af6-4e67-f6e695e6e4fc`, duración `00:00:00.0000001`.

### PU-183. Rechazar ID de sesión inválido

- **Clase:** `DominoAllFives.Server.Tests.SessionManagerTests`.
- **Caso ejecutable:** `CreateSession_InvalidPlayerId_ThrowsArgumentOutOfRangeException(-1)`.
- **Origen:** [SessionManagerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/SessionManagerTests.cs#L42).
- **Datos:** `playerId=-1`
- **Precondiciones:** playerId=-1.
- **Postcondiciones:** No se crea sesión válida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `34a41cbd-5c87-ecac-63ff-200a9ad816c2`, duración `00:00:00.0000001`.

### PU-184. Rechazar ID de sesión inválido

- **Clase:** `DominoAllFives.Server.Tests.SessionManagerTests`.
- **Caso ejecutable:** `CreateSession_InvalidPlayerId_ThrowsArgumentOutOfRangeException(0)`.
- **Origen:** [SessionManagerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/SessionManagerTests.cs#L42).
- **Datos:** `playerId=0`
- **Precondiciones:** playerId=0.
- **Postcondiciones:** No se crea sesión válida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `56872015-d398-f64b-7f0d-b792a6383bd6`, duración `00:00:00.0000001`.

### PU-185. Rechazar ID de sesión inválido

- **Clase:** `DominoAllFives.Server.Tests.SessionManagerTests`.
- **Caso ejecutable:** `CreateSession_InvalidPlayerId_ThrowsArgumentOutOfRangeException(int.MinValue)`.
- **Origen:** [SessionManagerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/SessionManagerTests.cs#L42).
- **Datos:** `playerId=int.MinValue`
- **Precondiciones:** playerId=int.MinValue.
- **Postcondiciones:** No se crea sesión válida.
- **Resultado esperado:** ArgumentOutOfRangeException.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ab5aedcb-7b87-866c-4492-b876b17478f2`, duración `00:00:00.0000001`.

### PU-186. Rechazar clave de consulta vacía

- **Clase:** `DominoAllFives.Server.Tests.SessionManagerTests`.
- **Caso ejecutable:** `GetPlayerId_BlankKey_ThrowsArgumentException("   ")`.
- **Origen:** [SessionManagerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/SessionManagerTests.cs#L118).
- **Datos:** `sessionKey="   "`
- **Precondiciones:** sessionKey="   ".
- **Postcondiciones:** Consulta rechazada.
- **Resultado esperado:** ArgumentException.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `b8066264-2f26-11a8-7f3b-9577bddc9354`, duración `00:00:00.0000001`.

### PU-187. Rechazar clave de consulta vacía

- **Clase:** `DominoAllFives.Server.Tests.SessionManagerTests`.
- **Caso ejecutable:** `GetPlayerId_BlankKey_ThrowsArgumentException("")`.
- **Origen:** [SessionManagerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/SessionManagerTests.cs#L118).
- **Datos:** `sessionKey=""`
- **Precondiciones:** sessionKey="".
- **Postcondiciones:** Consulta rechazada.
- **Resultado esperado:** ArgumentException.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `31f15149-59d4-79a4-f3f0-b1a5632c2d6b`, duración `00:00:00.0000001`.

### PU-188. Rechazar clave de consulta null

- **Clase:** `DominoAllFives.Server.Tests.SessionManagerTests`.
- **Caso ejecutable:** `GetPlayerId_NullKey_ThrowsArgumentNullException`.
- **Origen:** [SessionManagerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/SessionManagerTests.cs#L106).
- **Datos:** Sin parámetros; valores de preparación descritos abajo.
- **Precondiciones:** sessionKey null.
- **Postcondiciones:** Consulta rechazada.
- **Resultado esperado:** ArgumentNullException.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `16720770-a67f-a1b7-78ec-73b0a9a47464`, duración `00:00:00.0000001`.

### PU-189. Generar cada combinación doble seis exactamente una vez

- **Clase:** `DominoAllFives.Server.Tests.DeckGeneratorTests`.
- **Caso ejecutable:** `Generate_DoubleSixDeck_ContainsEveryValuePairOnce`.
- **Origen:** [DeckGeneratorTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/DeckGeneratorTests.cs#L11).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** DeckGenerator sin estado previo; conjunto esperado de las 28 parejas canónicas 0-0 a 6-6.
- **Postcondiciones:** Mazo generado.
- **Resultado esperado:** 28 fichas; 28 IDs distintos; conjunto de valores igual al doble seis completo.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `89cccbdd-4df3-ee80-9219-70bcc084eaac`, duración `00:00:00.0010000`.

### PU-190. Generar mazos independientes en llamadas sucesivas

- **Clase:** `DominoAllFives.Server.Tests.DeckGeneratorTests`.
- **Caso ejecutable:** `Generate_RepeatedCall_ReturnsIndependentDeck`.
- **Origen:** [DeckGeneratorTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/DeckGeneratorTests.cs#L68).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** Un mazo ya generado; mismo DeckGenerator.
- **Postcondiciones:** Se genera segundo mazo y se vacía el primero.
- **Resultado esperado:** El segundo mazo conserva 28 fichas.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8358f6ad-4afc-83fc-6ec0-5b022b3e151f`, duración `00:00:00.0010000`.

### PU-191. Asignar cinco poderes admitidos

- **Clase:** `DominoAllFives.Server.Tests.DeckGeneratorTests`.
- **Caso ejecutable:** `Generate_SpecialTiles_AssignsExactlyFiveSupportedPowers`.
- **Origen:** [DeckGeneratorTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/DeckGeneratorTests.cs#L40).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** DeckGenerator sin estado previo.
- **Postcondiciones:** Mazo generado con poderes.
- **Resultado esperado:** 23 fichas None y 5 con Block o DoublePoints, sin exigir presencia de ambos poderes.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `2f9471f4-8ee5-61cd-c377-963d80a8cf51`, duración `00:00:00.0000001`.

### PU-192. Conservar pozo y manos al modificar la lista de origen

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_SourceDeckChanges_PreservesPreparedStockAndHands`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L101).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** Dos jugadores y mazo completo; preparación correcta capturada en PreparedRound.
- **Postcondiciones:** Vaciar la lista original no cambia las manos, el orden ni el pozo del resultado preparado.
- **Resultado esperado:** Manos, identificadores y puntuaciones de los participantes preparados, y cola, idénticos a los capturados antes del vaciado.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f1e3afda-c1ac-08b4-dba7-d0762d4bb51f`, duración `00:00:00.0000001`.

### PU-193. Preparar manos sin modificar jugadores originales

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_ExistingHands_ReturnsNewHandsWithoutChangingPlayers(2,7,14)`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L167).
- **Datos:** `playerCount=2; handSize=7; stockCount=14`
- **Precondiciones:** 2 jugadores con mano anterior y puntos PlayerId por 10; mazo fijo con 6-6 y 5-5 primero.
- **Postcondiciones:** El resultado contiene manos nuevas; los jugadores auxiliares conservan su identidad, mano y puntuación previas.
- **Resultado esperado:** Reparto exacto por PlayerId y tamaños indicados; cola con el segmento restante y ficha de salida; estado original de jugadores sin cambios.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8bcf628a-5966-6f59-f956-4562d3186a47`, duración `00:00:00.0010000`.

### PU-194. Preparar manos sin modificar jugadores originales

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_ExistingHands_ReturnsNewHandsWithoutChangingPlayers(3,5,13)`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L167).
- **Datos:** `playerCount=3; handSize=5; stockCount=13`
- **Precondiciones:** 3 jugadores con mano anterior y puntos PlayerId por 10; mazo fijo con 6-6 y 5-5 primero.
- **Postcondiciones:** El resultado contiene manos nuevas; los jugadores auxiliares conservan su identidad, mano y puntuación previas.
- **Resultado esperado:** Reparto exacto por PlayerId y tamaños indicados; cola con el segmento restante y ficha de salida; estado original de jugadores sin cambios.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `0493ce22-a37f-b76a-7b14-9b8942e26e38`, duración `00:00:00.0000001`.

### PU-195. Preparar manos sin modificar jugadores originales

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_ExistingHands_ReturnsNewHandsWithoutChangingPlayers(4,5,8)`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L167).
- **Datos:** `playerCount=4; handSize=5; stockCount=8`
- **Precondiciones:** 4 jugadores con mano anterior y puntos PlayerId por 10; mazo fijo con 6-6 y 5-5 primero.
- **Postcondiciones:** El resultado contiene manos nuevas; los jugadores auxiliares conservan su identidad, mano y puntuación previas.
- **Resultado esperado:** Reparto exacto por PlayerId y tamaños indicados; cola con el segmento restante y ficha de salida; estado original de jugadores sin cambios.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `027133f1-6d9f-53a4-fd0f-1be5285fce93`, duración `00:00:00.0000001`.

### PU-196. Conservar preparación anterior ante siguiente mazo inválido

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_InvalidNextDeck_PreservesPreviousPreparation`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L286).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** Primera preparación correcta con mazo completo; segundo mazo de 27 fichas suministrado directamente.
- **Postcondiciones:** El resultado previo conserva sus manos, orden y pozo después de rechazar el mazo incompleto.
- **Resultado esperado:** ArgumentException; snapshot de jugadores y cola anterior idénticos a los previos al intento.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `7ac63516-1acc-96c2-7b2d-59c8392cded0`, duración `00:00:00.0010000`.

### PU-197. Rechazar mazo inválido sin alterar jugadores

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_InvalidDeck_PreservesInputs(0,System.ArgumentNullException)`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L254).
- **Datos:** `scenario=0, System.ArgumentNullException`
- **Precondiciones:** Identificadores 1 y 2; mazo inválido según el escenario individual indicado en Datos.
- **Postcondiciones:** Se rechaza la preparación sin modificar la lista de identificadores ni el mazo recibido.
- **Resultado esperado:** ArgumentNullException; identificadores y contenido del mazo idénticos a sus valores previos.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `55492144-f300-b1f0-323f-98e9fae36165`, duración `00:00:00.0010000`.

### PU-198. Rechazar mazo inválido sin alterar jugadores

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_InvalidDeck_PreservesInputs(1,System.ArgumentException)`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L254).
- **Datos:** `scenario=1, System.ArgumentException`
- **Precondiciones:** Identificadores 1 y 2; mazo inválido según el escenario individual indicado en Datos.
- **Postcondiciones:** Se rechaza la preparación sin modificar la lista de identificadores ni el mazo recibido.
- **Resultado esperado:** ArgumentException; identificadores y contenido del mazo idénticos a sus valores previos.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f8bdb424-afc2-759b-0981-5232bde3088c`, duración `00:00:00.0000001`.

### PU-199. Rechazar mazo inválido sin alterar jugadores

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_InvalidDeck_PreservesInputs(2,System.ArgumentException)`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L254).
- **Datos:** `scenario=2, System.ArgumentException`
- **Precondiciones:** Identificadores 1 y 2; mazo inválido según el escenario individual indicado en Datos.
- **Postcondiciones:** Se rechaza la preparación sin modificar la lista de identificadores ni el mazo recibido.
- **Resultado esperado:** ArgumentException; identificadores y contenido del mazo idénticos a sus valores previos.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `858d217c-1a36-69e9-e065-6a24223a6810`, duración `00:00:00.0000001`.

### PU-200. Rechazar mazo inválido sin alterar jugadores

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_InvalidDeck_PreservesInputs(3,System.ArgumentException)`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L254).
- **Datos:** `scenario=3, System.ArgumentException`
- **Precondiciones:** Identificadores 1 y 2; mazo inválido según el escenario individual indicado en Datos.
- **Postcondiciones:** Se rechaza la preparación sin modificar la lista de identificadores ni el mazo recibido.
- **Resultado esperado:** ArgumentException; identificadores y contenido del mazo idénticos a sus valores previos.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `6a0277b7-0605-dda3-901e-aa4f3cdf6ebc`, duración `00:00:00.0000001`.

### PU-201. Rechazar mazo inválido sin alterar jugadores

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_InvalidDeck_PreservesInputs(4,System.ArgumentException)`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L254).
- **Datos:** `scenario=4, System.ArgumentException`
- **Precondiciones:** Identificadores 1 y 2; mazo inválido según el escenario individual indicado en Datos.
- **Postcondiciones:** Se rechaza la preparación sin modificar la lista de identificadores ni el mazo recibido.
- **Resultado esperado:** ArgumentException; identificadores y contenido del mazo idénticos a sus valores previos.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a29ed95d-386d-c38c-79c9-c7c39aa7fd42`, duración `00:00:00.0000001`.

### PU-202. Rechazar mazo inválido sin alterar jugadores

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_InvalidDeck_PreservesInputs(5,System.ArgumentException)`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L254).
- **Datos:** `scenario=5, System.ArgumentException`
- **Precondiciones:** Identificadores 1 y 2; mazo inválido según el escenario individual indicado en Datos.
- **Postcondiciones:** Se rechaza la preparación sin modificar la lista de identificadores ni el mazo recibido.
- **Resultado esperado:** ArgumentException; identificadores y contenido del mazo idénticos a sus valores previos.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `0306d198-0fef-a3da-7424-f2bae2a4ed8b`, duración `00:00:00.0000001`.

### PU-203. Rechazar cantidad de jugadores de ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_InvalidPlayerCount_ReportsPlayerIdsArgument(0)`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L144).
- **Datos:** `playerCount=0`
- **Precondiciones:** 0 jugadores con identidad, puntos y mano previa.
- **Postcondiciones:** La preparación se rechaza antes del reparto.
- **Resultado esperado:** ArgumentException con ParamName=playerIds.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `46230229-d893-d5e3-6276-1d361bf3e3e1`, duración `00:00:00.0000001`.

### PU-204. Rechazar cantidad de jugadores de ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_InvalidPlayerCount_ReportsPlayerIdsArgument(1)`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L144).
- **Datos:** `playerCount=1`
- **Precondiciones:** 1 jugadores con identidad, puntos y mano previa.
- **Postcondiciones:** La preparación se rechaza antes del reparto.
- **Resultado esperado:** ArgumentException con ParamName=playerIds.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `c3d3d5f9-f38d-d55b-95d2-c194eda3a05d`, duración `00:00:00.0000001`.

### PU-205. Rechazar cantidad de jugadores de ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_InvalidPlayerCount_ReportsPlayerIdsArgument(5)`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L144).
- **Datos:** `playerCount=5`
- **Precondiciones:** 5 jugadores con identidad, puntos y mano previa.
- **Postcondiciones:** La preparación se rechaza antes del reparto.
- **Resultado esperado:** ArgumentException con ParamName=playerIds.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ca6e7c3e-50fd-5c85-044c-a0e56b1ab985`, duración `00:00:00.0000001`.

### PU-206. Rechazar lista de jugadores nula

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_NullPlayerIds_ReportsPlayerIdsArgument`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L122).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** RoundSetup concreto; lista de identificadores null y mazo completo.
- **Postcondiciones:** La preparación se rechaza antes del reparto.
- **Resultado esperado:** ArgumentNullException con ParamName=playerIds.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `07b0facf-846a-c1f1-0eb7-2c058534235b`, duración `00:00:00.0000001`.

### PU-207. Ordenar participantes según prioridad de salida

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_OpeningPriority_OrdersPlayersAndSelectsRequiredTile(0,1,0)`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L219).
- **Datos:** `scenario=0; openingPlayerId=1; openingValue=0`
- **Precondiciones:** Jugador 1 con 0-0 y jugador 2 con 5-6, sin otros dobles repartidos; dos jugadores con mazo fijo.
- **Postcondiciones:** PreparedRound ordena sus jugadores por la salida; los identificadores de entrada siguen en orden 1, 2.
- **Resultado esperado:** Primer jugador=1; valor de ficha obligatoria=0.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `37418437-02b0-5c37-c642-cd9c7328902c`, duración `00:00:00.0010000`.

### PU-208. Ordenar participantes según prioridad de salida

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_OpeningPriority_OrdersPlayersAndSelectsRequiredTile(1,2,66)`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L219).
- **Datos:** `scenario=1; openingPlayerId=2; openingValue=66`
- **Precondiciones:** Jugador 1 con 5-5 y jugador 2 con 6-6; dos jugadores con mazo fijo.
- **Postcondiciones:** PreparedRound ordena sus jugadores por la salida; los identificadores de entrada siguen en orden 1, 2.
- **Resultado esperado:** Primer jugador=2; valor de ficha obligatoria=66.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `fb211e11-0bbe-4062-7c41-8779d035b8ad`, duración `00:00:00.0000001`.

### PU-209. Ordenar participantes según prioridad de salida

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_OpeningPriority_OrdersPlayersAndSelectsRequiredTile(2,2,36)`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L219).
- **Datos:** `scenario=2; openingPlayerId=2; openingValue=36`
- **Precondiciones:** Sin dobles repartidos; máximas 4-5 y 3-6, con suma empatada; dos jugadores con mazo fijo.
- **Postcondiciones:** PreparedRound ordena sus jugadores por la salida; los identificadores de entrada siguen en orden 1, 2.
- **Resultado esperado:** Primer jugador=2; valor de ficha obligatoria=36.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `898c4a3e-0d3b-84e4-611f-d26045a1db5a`, duración `00:00:00.0000001`.

### PU-210. Acreditar exactamente el premio explicado de apertura

- **Clase:** `DominoAllFives.Server.Tests.PlayScoreTests`.
- **Caso ejecutable:** `Play_OpeningScore_AccreditsExactlyExplainedPoints(Block,1,10)`.
- **Origen:** [PlayScoreTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoreTests.cs#L15).
- **Datos:** `power=Block; multiplier=1; awardedPoints=10`
- **Precondiciones:** Mazo inicial fijo con 5-5 de poder Block; objetivo 250; sin puntos previos.
- **Postcondiciones:** Match acredita la jugada y conserva cero puntos para el oponente; LastPlay identifica jugador, ronda 1, ficha y extremo izquierdo.
- **Resultado esperado:** Base=10; multiplicador=1; premio explicado y puntos acreditados=10; RoundPoints=0.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `9cd2fb04-a945-2c9f-7e8f-57ea942b2f0b`, duración `00:00:00.0000001`.

### PU-211. Acreditar exactamente el premio explicado de apertura

- **Clase:** `DominoAllFives.Server.Tests.PlayScoreTests`.
- **Caso ejecutable:** `Play_OpeningScore_AccreditsExactlyExplainedPoints(DoublePoints,2,20)`.
- **Origen:** [PlayScoreTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoreTests.cs#L15).
- **Datos:** `power=DoublePoints; multiplier=2; awardedPoints=20`
- **Precondiciones:** Mazo inicial fijo con 5-5 de poder DoublePoints; objetivo 250; sin puntos previos.
- **Postcondiciones:** Match acredita la jugada y conserva cero puntos para el oponente; LastPlay identifica jugador, ronda 1, ficha y extremo izquierdo.
- **Resultado esperado:** Base=10; multiplicador=2; premio explicado y puntos acreditados=20; RoundPoints=0.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `70e7641d-6371-d431-6a8e-ad1fc72358bf`, duración `00:00:00.0000001`.

### PU-212. Acreditar exactamente el premio explicado de apertura

- **Clase:** `DominoAllFives.Server.Tests.PlayScoreTests`.
- **Caso ejecutable:** `Play_OpeningScore_AccreditsExactlyExplainedPoints(None,1,10)`.
- **Origen:** [PlayScoreTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoreTests.cs#L15).
- **Datos:** `power=None; multiplier=1; awardedPoints=10`
- **Precondiciones:** Mazo inicial fijo con 5-5 de poder None; objetivo 250; sin puntos previos.
- **Postcondiciones:** Match acredita la jugada y conserva cero puntos para el oponente; LastPlay identifica jugador, ronda 1, ficha y extremo izquierdo.
- **Resultado esperado:** Base=10; multiplicador=1; premio explicado y puntos acreditados=10; RoundPoints=0.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `30df8753-5a5e-3314-5512-5a7741a27d12`, duración `00:00:00.0010000`.

### PU-213. Duplicar jugada roja sin duplicar premio de cierre

- **Clase:** `DominoAllFives.Server.Tests.PlayScoreTests`.
- **Caso ejecutable:** `Play_RedLastTile_DoublesPlayWithoutDoublingRoundAward`.
- **Origen:** [PlayScoreTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoreTests.cs#L51).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** Mazo fijo; 14 acciones legales; jugador 1 con 15 puntos; última ficha 5-6 roja; objetivo 250.
- **Postcondiciones:** Se cierra la ronda y se prepara la ronda 2 con el marcador correcto.
- **Resultado esperado:** Base=15; multiplicador=2; jugada=30; RoundPoints y premio de ronda=5; marcador del resumen y del jugador=50.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `3fcc2ff7-512d-ea77-5c22-649ae1996422`, duración `00:00:00.0010000`.

### PU-214. Evaluar doble blanco sin premio

- **Clase:** `DominoAllFives.Server.Tests.PlayScoringTests`.
- **Caso ejecutable:** `Evaluate_BlankDouble_ReportsZeroAward(DoublePoints,2)`.
- **Origen:** [PlayScoringTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoringTests.cs#L64).
- **Datos:** `power=DoublePoints; multiplier=2`
- **Precondiciones:** Board real con 0-0 de poder DoublePoints colocado en turno 0.
- **Postcondiciones:** PlayScore contiene la explicación del doble inicial.
- **Resultado esperado:** Total=0; base=0; multiplicador=2; premio=0; EndValues=[0]; IncludesOpeningDouble=true.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `3ee3dc12-370c-c7dc-37ac-318e63cab480`, duración `00:00:00.0000001`.

### PU-215. Evaluar doble blanco sin premio

- **Clase:** `DominoAllFives.Server.Tests.PlayScoringTests`.
- **Caso ejecutable:** `Evaluate_BlankDouble_ReportsZeroAward(None,1)`.
- **Origen:** [PlayScoringTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoringTests.cs#L64).
- **Datos:** `power=None; multiplier=1`
- **Precondiciones:** Board real con 0-0 de poder None colocado en turno 0.
- **Postcondiciones:** PlayScore contiene la explicación del doble inicial.
- **Resultado esperado:** Total=0; base=0; multiplicador=1; premio=0; EndValues=[0]; IncludesOpeningDouble=true.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `844b0709-6479-e9d6-922e-cdd5ee943072`, duración `00:00:00.0000001`.

### PU-216. Excluir y explicar extremo bloqueado

- **Clase:** `DominoAllFives.Server.Tests.PlayScoringTests`.
- **Caso ejecutable:** `Evaluate_BlockedEnd_ExcludesItsValueAndExplainsBlock`.
- **Origen:** [PlayScoringTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoringTests.cs#L135).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** 5-2 inicial; 2-4 morada a la derecha en turno 1; 0-5 a la izquierda en turno 2.
- **Postcondiciones:** Se evalúa la jugada del turno 2 con bloqueo vigente.
- **Resultado esperado:** EndValues=[0]; BlockedEnds=[Right]; total, base y premio=0.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ad92479f-5a9e-388f-1fa2-f38888c89713`, duración `00:00:00.0010000`.

### PU-217. Conservar explicación al cambiar el tablero

- **Clase:** `DominoAllFives.Server.Tests.PlayScoringTests`.
- **Caso ejecutable:** `Evaluate_BoardChanges_PreservesPreviousExplanation`.
- **Origen:** [PlayScoringTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoringTests.cs#L178).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** Tablero con Right bloqueado en turno 2 y primera evaluación capturada; después se coloca 4-5 a la derecha en turno 3.
- **Postcondiciones:** La segunda evaluación no modifica el resultado anterior.
- **Resultado esperado:** Resultado anterior: EndValues=[0], BlockedEnds=[Right], premio=0; resultado nuevo: EndValues=[0,5], sin bloqueos y premio=5.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `e7ade3a6-bdfe-b500-edd9-1b755f1e1e73`, duración `00:00:00.0010000`.

### PU-218. Puntuar extremo liberado tras bloqueo

- **Clase:** `DominoAllFives.Server.Tests.PlayScoringTests`.
- **Caso ejecutable:** `Evaluate_ExpiredBlock_IncludesReleasedEnd`.
- **Origen:** [PlayScoringTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoringTests.cs#L158).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** Tablero con bloqueo en turno 2; 4-5 colocada a la derecha en turno 3.
- **Postcondiciones:** Se incluye el extremo liberado en la explicación.
- **Resultado esperado:** EndValues=[0,5]; total=5; premio=5; cero extremos bloqueados.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `717e9bb8-003f-1ff4-c32a-d841ad5ddae1`, duración `00:00:00.0000001`.

### PU-219. Rechazar contexto de evaluación inválido

- **Clase:** `DominoAllFives.Server.Tests.PlayScoringTests`.
- **Caso ejecutable:** `Evaluate_InvalidBoardOrTurn_ReportsFailure(0,System.ArgumentNullException,"board")`.
- **Origen:** [PlayScoringTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoringTests.cs#L206).
- **Datos:** `scenario=0; exceptionType=System.ArgumentNullException; parameterName="board"`
- **Precondiciones:** board=null; turno 0.
- **Postcondiciones:** No se devuelve una evaluación válida.
- **Resultado esperado:** System.ArgumentNullException; ParamName="board".
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `672aac5a-5f52-fd95-9a68-e401b6d374a5`, duración `00:00:00.0000001`.

### PU-220. Rechazar contexto de evaluación inválido

- **Clase:** `DominoAllFives.Server.Tests.PlayScoringTests`.
- **Caso ejecutable:** `Evaluate_InvalidBoardOrTurn_ReportsFailure(1,System.ArgumentOutOfRangeException,"turnNumber")`.
- **Origen:** [PlayScoringTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoringTests.cs#L206).
- **Datos:** `scenario=1; exceptionType=System.ArgumentOutOfRangeException; parameterName="turnNumber"`
- **Precondiciones:** Board con 0-0 colocada; turnNumber=-1.
- **Postcondiciones:** No se devuelve una evaluación válida.
- **Resultado esperado:** System.ArgumentOutOfRangeException; ParamName="turnNumber".
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `16f87f10-5ea5-05f9-f916-56282ec4bfbe`, duración `00:00:00.0000001`.

### PU-221. Rechazar contexto de evaluación inválido

- **Clase:** `DominoAllFives.Server.Tests.PlayScoringTests`.
- **Caso ejecutable:** `Evaluate_InvalidBoardOrTurn_ReportsFailure(2,System.InvalidOperationException,null)`.
- **Origen:** [PlayScoringTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoringTests.cs#L206).
- **Datos:** `scenario=2; exceptionType=System.InvalidOperationException; parameterName=null`
- **Precondiciones:** Board vacío; turno 0.
- **Postcondiciones:** No se devuelve una evaluación válida.
- **Resultado esperado:** System.InvalidOperationException; ParamName=null.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ca9552b6-de14-e461-9ff1-ee734fe6220e`, duración `00:00:00.0000001`.

### PU-222. Conservar suma sin conceder puntos fuera de múltiplo de cinco

- **Clase:** `DominoAllFives.Server.Tests.PlayScoringTests`.
- **Caso ejecutable:** `Evaluate_NonScoringTotal_PreservesTotalWithoutAward(DoublePoints,2)`.
- **Origen:** [PlayScoringTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoringTests.cs#L47).
- **Datos:** `power=DoublePoints; multiplier=2`
- **Precondiciones:** Board real con 3-3 de poder DoublePoints colocado en turno 0.
- **Postcondiciones:** PlayScore explica el total aunque no exista premio.
- **Resultado esperado:** Total=6; base=0; multiplicador=2; premio=0.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ce91b5fc-6e8a-50f2-ce21-fe3b737de9dc`, duración `00:00:00.0000001`.

### PU-223. Conservar suma sin conceder puntos fuera de múltiplo de cinco

- **Clase:** `DominoAllFives.Server.Tests.PlayScoringTests`.
- **Caso ejecutable:** `Evaluate_NonScoringTotal_PreservesTotalWithoutAward(None,1)`.
- **Origen:** [PlayScoringTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoringTests.cs#L47).
- **Datos:** `power=None; multiplier=1`
- **Precondiciones:** Board real con 3-3 de poder None colocado en turno 0.
- **Postcondiciones:** PlayScore explica el total aunque no exista premio.
- **Resultado esperado:** Total=6; base=0; multiplicador=1; premio=0.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `1adf15e7-d352-bc32-76ca-11f373f57414`, duración `00:00:00.0000001`.

### PU-224. Evaluar premio y explicación del doble inicial

- **Clase:** `DominoAllFives.Server.Tests.PlayScoringTests`.
- **Caso ejecutable:** `Evaluate_OpeningDouble_ReportsExactAward(Block,1,10)`.
- **Origen:** [PlayScoringTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoringTests.cs#L13).
- **Datos:** `power=Block; multiplier=1; awardedPoints=10`
- **Precondiciones:** Board real con 5-5 de poder Block colocado a la izquierda en turno 0.
- **Postcondiciones:** El resultado identifica la ficha y el extremo reales de la colocación.
- **Resultado esperado:** Total y base=10; multiplicador=1; premio=10; EndValues=[10]; doble inicial incluido; sin bloqueos del turno actual.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `682b77f2-03a8-3a18-6bec-49ca3de42e5b`, duración `00:00:00.0000001`.

### PU-225. Evaluar premio y explicación del doble inicial

- **Clase:** `DominoAllFives.Server.Tests.PlayScoringTests`.
- **Caso ejecutable:** `Evaluate_OpeningDouble_ReportsExactAward(DoublePoints,2,20)`.
- **Origen:** [PlayScoringTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoringTests.cs#L13).
- **Datos:** `power=DoublePoints; multiplier=2; awardedPoints=20`
- **Precondiciones:** Board real con 5-5 de poder DoublePoints colocado a la izquierda en turno 0.
- **Postcondiciones:** El resultado identifica la ficha y el extremo reales de la colocación.
- **Resultado esperado:** Total y base=10; multiplicador=2; premio=20; EndValues=[10]; doble inicial incluido; sin bloqueos del turno actual.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f0b6705c-a55f-022b-4064-7765304c286d`, duración `00:00:00.0000001`.

### PU-226. Evaluar premio y explicación del doble inicial

- **Clase:** `DominoAllFives.Server.Tests.PlayScoringTests`.
- **Caso ejecutable:** `Evaluate_OpeningDouble_ReportsExactAward(None,1,10)`.
- **Origen:** [PlayScoringTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoringTests.cs#L13).
- **Datos:** `power=None; multiplier=1; awardedPoints=10`
- **Precondiciones:** Board real con 5-5 de poder None colocado a la izquierda en turno 0.
- **Postcondiciones:** El resultado identifica la ficha y el extremo reales de la colocación.
- **Resultado esperado:** Total y base=10; multiplicador=1; premio=10; EndValues=[10]; doble inicial incluido; sin bloqueos del turno actual.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `fb5c9ae7-afc9-998c-6428-5dc769686e5d`, duración `00:00:00.0000001`.

### PU-227. Contar una sola vez el doble inicial con extremos libres

- **Clase:** `DominoAllFives.Server.Tests.PlayScoringTests`.
- **Caso ejecutable:** `Evaluate_OpeningDoubleWithUnusedEnds_CountsOpeningOnlyOnce`.
- **Origen:** [PlayScoringTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoringTests.cs#L120).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** 5-5 inicial seguido de 0-5 a la izquierda en turno 1; quedan tres extremos iniciales libres.
- **Postcondiciones:** Se evalúa el aporte del doble sin triplicarlo.
- **Resultado esperado:** EndValues=[0,10]; total=10; IncludesOpeningDouble=true.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8ed8dab1-3248-49b2-ccbf-686380fbd1e9`, duración `00:00:00.0000001`.

### PU-228. Puntuar ambas mitades del doble terminal

- **Clase:** `DominoAllFives.Server.Tests.PlayScoringTests`.
- **Caso ejecutable:** `Evaluate_TerminalDouble_CountsBothHalves(DoublePoints,2,20)`.
- **Origen:** [PlayScoringTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoringTests.cs#L87).
- **Datos:** `power=DoublePoints; multiplier=2; awardedPoints=20`
- **Precondiciones:** 0-5 inicial; 5-5 de poder DoublePoints colocado a la derecha en turno 1.
- **Postcondiciones:** El resultado conserva ficha y extremo derecho; no identifica un doble inicial.
- **Resultado esperado:** EndValues=[0,10]; total y base=10; multiplicador=2; premio=20; IncludesOpeningDouble=false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `22109afa-1ec6-7f20-a873-06af1ab42dca`, duración `00:00:00.0000001`.

### PU-229. Puntuar ambas mitades del doble terminal

- **Clase:** `DominoAllFives.Server.Tests.PlayScoringTests`.
- **Caso ejecutable:** `Evaluate_TerminalDouble_CountsBothHalves(None,1,10)`.
- **Origen:** [PlayScoringTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/PlayScoringTests.cs#L87).
- **Datos:** `power=None; multiplier=1; awardedPoints=10`
- **Precondiciones:** 0-5 inicial; 5-5 de poder None colocado a la derecha en turno 1.
- **Postcondiciones:** El resultado conserva ficha y extremo derecho; no identifica un doble inicial.
- **Resultado esperado:** EndValues=[0,10]; total y base=10; multiplicador=1; premio=10; IncludesOpeningDouble=false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `121c317b-ea97-56cf-5890-c847fbb7c5b1`, duración `00:00:00.0000001`.

### PU-230. Proteger resumen autorizado frente a cambios del contrato

- **Clase:** `DominoAllFives.Server.Tests.MatchRoundTests`.
- **Caso ejecutable:** `CreateView_ChangedRoundContract_PreservesAuthoritativeRound`.
- **Origen:** [MatchRoundTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRoundTests.cs#L112).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** Partida con mazo fijo del escenario 2, objetivo 250 y 14 acciones legales; resumen de primera ronda convertido a MatchView.
- **Postcondiciones:** Se modifica una ficha revelada del jugador 2 y se vacían su mano contractual y los marcadores del contrato; el dominio permanece intacto.
- **Resultado esperado:** Resumen autorizado conserva dos marcadores, 100 puntos del jugador 1 y la cantidad y primer valor previos de la mano del jugador 2.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `fb3dafe0-5187-94a6-7b3b-0b21663cffcc`, duración `00:00:00.0030000`.

### PU-231. Rechazar argumentos inválidos al resolver ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `Resolve_InvalidRound_ReportsArgument("Blocked",0,System.ArgumentNullException,"players")`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L195).
- **Datos:** `operation="Blocked"; scenario=0; exceptionType=System.ArgumentNullException; parameterName="players"`
- **Precondiciones:** Operación "Blocked"; players=null.
- **Postcondiciones:** La evaluación no produce un resumen válido.
- **Resultado esperado:** System.ArgumentNullException; ParamName="players".
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `b1b2e53e-9571-2f0d-65a8-2ddcd1674632`, duración `00:00:00.0000001`.

### PU-232. Rechazar argumentos inválidos al resolver ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `Resolve_InvalidRound_ReportsArgument("Blocked",1,System.ArgumentException,"players")`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L195).
- **Datos:** `operation="Blocked"; scenario=1; exceptionType=System.ArgumentException; parameterName="players"`
- **Precondiciones:** Operación "Blocked"; lista de cero jugadores.
- **Postcondiciones:** La evaluación no produce un resumen válido.
- **Resultado esperado:** System.ArgumentException; ParamName="players".
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `d8e82a1d-1378-0f50-f281-730c5d96645c`, duración `00:00:00.0000001`.

### PU-233. Rechazar argumentos inválidos al resolver ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `Resolve_InvalidRound_ReportsArgument("Blocked",2,System.ArgumentException,"players")`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L195).
- **Datos:** `operation="Blocked"; scenario=2; exceptionType=System.ArgumentException; parameterName="players"`
- **Precondiciones:** Operación "Blocked"; lista de un jugador.
- **Postcondiciones:** La evaluación no produce un resumen válido.
- **Resultado esperado:** System.ArgumentException; ParamName="players".
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `33f93770-6f11-1c56-b587-be599e6d4e38`, duración `00:00:00.0000001`.

### PU-234. Rechazar argumentos inválidos al resolver ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `Resolve_InvalidRound_ReportsArgument("Blocked",3,System.ArgumentException,"players")`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L195).
- **Datos:** `operation="Blocked"; scenario=3; exceptionType=System.ArgumentException; parameterName="players"`
- **Precondiciones:** Operación "Blocked"; lista de cinco jugadores.
- **Postcondiciones:** La evaluación no produce un resumen válido.
- **Resultado esperado:** System.ArgumentException; ParamName="players".
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `06c9ff45-2b66-efa9-b8f2-97f422234cce`, duración `00:00:00.0000001`.

### PU-235. Rechazar argumentos inválidos al resolver ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `Resolve_InvalidRound_ReportsArgument("Blocked",4,System.ArgumentOutOfRangeException,"roundNumber")`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L195).
- **Datos:** `operation="Blocked"; scenario=4; exceptionType=System.ArgumentOutOfRangeException; parameterName="roundNumber"`
- **Precondiciones:** Operación "Blocked"; roundNumber=0 con jugadores válidos.
- **Postcondiciones:** La evaluación no produce un resumen válido.
- **Resultado esperado:** System.ArgumentOutOfRangeException; ParamName="roundNumber".
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ecf4019b-765a-977c-e370-d3623393f020`, duración `00:00:00.0000001`.

### PU-236. Rechazar argumentos inválidos al resolver ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `Resolve_InvalidRound_ReportsArgument("Blocked",5,System.ArgumentOutOfRangeException,"roundNumber")`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L195).
- **Datos:** `operation="Blocked"; scenario=5; exceptionType=System.ArgumentOutOfRangeException; parameterName="roundNumber"`
- **Precondiciones:** Operación "Blocked"; roundNumber=-1 con jugadores válidos.
- **Postcondiciones:** La evaluación no produce un resumen válido.
- **Resultado esperado:** System.ArgumentOutOfRangeException; ParamName="roundNumber".
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `42486b18-bbea-ee60-35ed-bcf0804dbdbf`, duración `00:00:00.0000001`.

### PU-237. Rechazar argumentos inválidos al resolver ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `Resolve_InvalidRound_ReportsArgument("PlayedOut",0,System.ArgumentNullException,"players")`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L195).
- **Datos:** `operation="PlayedOut"; scenario=0; exceptionType=System.ArgumentNullException; parameterName="players"`
- **Precondiciones:** Operación "PlayedOut"; players=null.
- **Postcondiciones:** La evaluación no produce un resumen válido.
- **Resultado esperado:** System.ArgumentNullException; ParamName="players".
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `910b0d95-9fcb-c837-076c-9af5aa42808c`, duración `00:00:00.0020000`.

### PU-238. Rechazar argumentos inválidos al resolver ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `Resolve_InvalidRound_ReportsArgument("PlayedOut",1,System.ArgumentException,"players")`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L195).
- **Datos:** `operation="PlayedOut"; scenario=1; exceptionType=System.ArgumentException; parameterName="players"`
- **Precondiciones:** Operación "PlayedOut"; lista de cero jugadores.
- **Postcondiciones:** La evaluación no produce un resumen válido.
- **Resultado esperado:** System.ArgumentException; ParamName="players".
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `e8ba5115-af3a-949b-6227-5361e746fe3c`, duración `00:00:00.0000001`.

### PU-239. Rechazar argumentos inválidos al resolver ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `Resolve_InvalidRound_ReportsArgument("PlayedOut",2,System.ArgumentException,"players")`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L195).
- **Datos:** `operation="PlayedOut"; scenario=2; exceptionType=System.ArgumentException; parameterName="players"`
- **Precondiciones:** Operación "PlayedOut"; lista de un jugador.
- **Postcondiciones:** La evaluación no produce un resumen válido.
- **Resultado esperado:** System.ArgumentException; ParamName="players".
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `cfab2295-ffcf-e109-82fb-31c647af6e54`, duración `00:00:00.0000001`.

### PU-240. Rechazar argumentos inválidos al resolver ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `Resolve_InvalidRound_ReportsArgument("PlayedOut",3,System.ArgumentException,"players")`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L195).
- **Datos:** `operation="PlayedOut"; scenario=3; exceptionType=System.ArgumentException; parameterName="players"`
- **Precondiciones:** Operación "PlayedOut"; lista de cinco jugadores.
- **Postcondiciones:** La evaluación no produce un resumen válido.
- **Resultado esperado:** System.ArgumentException; ParamName="players".
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a4a1856b-39e7-8f42-1486-05e86c4a3d03`, duración `00:00:00.0000001`.

### PU-241. Rechazar argumentos inválidos al resolver ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `Resolve_InvalidRound_ReportsArgument("PlayedOut",4,System.ArgumentOutOfRangeException,"roundNumber")`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L195).
- **Datos:** `operation="PlayedOut"; scenario=4; exceptionType=System.ArgumentOutOfRangeException; parameterName="roundNumber"`
- **Precondiciones:** Operación "PlayedOut"; roundNumber=0 con jugadores válidos.
- **Postcondiciones:** La evaluación no produce un resumen válido.
- **Resultado esperado:** System.ArgumentOutOfRangeException; ParamName="roundNumber".
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8605ae19-b4c7-7364-b370-c04c1a1fe8a9`, duración `00:00:00.0000001`.

### PU-242. Rechazar argumentos inválidos al resolver ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `Resolve_InvalidRound_ReportsArgument("PlayedOut",5,System.ArgumentOutOfRangeException,"roundNumber")`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L195).
- **Datos:** `operation="PlayedOut"; scenario=5; exceptionType=System.ArgumentOutOfRangeException; parameterName="roundNumber"`
- **Precondiciones:** Operación "PlayedOut"; roundNumber=-1 con jugadores válidos.
- **Postcondiciones:** La evaluación no produce un resumen válido.
- **Resultado esperado:** System.ArgumentOutOfRangeException; ParamName="roundNumber".
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f949fbfe-299e-2788-ad55-8dcdc7cf9b60`, duración `00:00:00.0000001`.

### PU-243. Resolver mínimo de manos y empate por bloqueo

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolveBlocked_RemainingHands_SelectsWinnerOrTieWithoutMutation(0,2,20)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L58).
- **Datos:** `scenario=0; winnerId=2; awardedPoints=20`
- **Precondiciones:** Ronda 4; manos restantes con puntos [12,6]; marcadores iniciales PlayerId por 10.
- **Postcondiciones:** Los participantes conservan orden, identidad, puntos y fichas; solo se proyecta el resultado.
- **Resultado esperado:** WinnerId=2; premio=20; marcadores proyectados=[10,40]; RoundNumber=4.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `9354f70a-a5c0-6e72-c6c2-2d521de065fe`, duración `00:00:00.0020000`.

### PU-244. Resolver mínimo de manos y empate por bloqueo

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolveBlocked_RemainingHands_SelectsWinnerOrTieWithoutMutation(1,3,15)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L58).
- **Datos:** `scenario=1; winnerId=3; awardedPoints=15`
- **Precondiciones:** Ronda 4; manos restantes con puntos [6,6,2]: un mínimo menor aparece después del empate; marcadores iniciales PlayerId por 10.
- **Postcondiciones:** Los participantes conservan orden, identidad, puntos y fichas; solo se proyecta el resultado.
- **Resultado esperado:** WinnerId=3; premio=15; marcadores proyectados=[10,20,45]; RoundNumber=4.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `6a7c9513-624c-8e81-9c24-50459f5fe008`, duración `00:00:00.0000001`.

### PU-245. Resolver mínimo de manos y empate por bloqueo

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolveBlocked_RemainingHands_SelectsWinnerOrTieWithoutMutation(2,null,0)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L58).
- **Datos:** `scenario=2; winnerId=null; awardedPoints=0`
- **Precondiciones:** Ronda 4; manos restantes con puntos [6,6,8]: dos mínimos empatados; marcadores iniciales PlayerId por 10.
- **Postcondiciones:** Los participantes conservan orden, identidad, puntos y fichas; solo se proyecta el resultado.
- **Resultado esperado:** WinnerId=null; premio=0; marcadores proyectados=[10,20,30]; RoundNumber=4.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `05d0a257-f622-3201-5d2b-ebd40ead8f30`, duración `00:00:00.0000001`.

### PU-246. Resolver mínimo de manos y empate por bloqueo

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolveBlocked_RemainingHands_SelectsWinnerOrTieWithoutMutation(3,null,0)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L58).
- **Datos:** `scenario=3; winnerId=null; awardedPoints=0`
- **Precondiciones:** Ronda 4; manos restantes con puntos [4,6,4,8]: empate no contiguo; marcadores iniciales PlayerId por 10.
- **Postcondiciones:** Los participantes conservan orden, identidad, puntos y fichas; solo se proyecta el resultado.
- **Resultado esperado:** WinnerId=null; premio=0; marcadores proyectados=[10,20,30,40]; RoundNumber=4.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `c6600274-e3f5-b0e4-af90-a439196887e6`, duración `00:00:00.0000001`.

### PU-247. Resolver mínimo de manos y empate por bloqueo

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolveBlocked_RemainingHands_SelectsWinnerOrTieWithoutMutation(4,3,20)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L58).
- **Datos:** `scenario=4; winnerId=3; awardedPoints=20`
- **Precondiciones:** Ronda 4; manos restantes con puntos [6,6,3,4]: mínimo único posterior; marcadores iniciales PlayerId por 10.
- **Postcondiciones:** Los participantes conservan orden, identidad, puntos y fichas; solo se proyecta el resultado.
- **Resultado esperado:** WinnerId=3; premio=20; marcadores proyectados=[10,20,50,40]; RoundNumber=4.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `afd39a09-2869-bc48-8a60-2e7cbf125c34`, duración `00:00:00.0000001`.

### PU-248. Resolver mínimo de manos y empate por bloqueo

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolveBlocked_RemainingHands_SelectsWinnerOrTieWithoutMutation(5,null,0)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L58).
- **Datos:** `scenario=5; winnerId=null; awardedPoints=0`
- **Precondiciones:** Ronda 4; manos restantes con puntos [6,6,6,6]: empate de todos; marcadores iniciales PlayerId por 10.
- **Postcondiciones:** Los participantes conservan orden, identidad, puntos y fichas; solo se proyecta el resultado.
- **Resultado esperado:** WinnerId=null; premio=0; marcadores proyectados=[10,20,30,40]; RoundNumber=4.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `347fb3c0-77c6-da83-6398-5f0924b5587a`, duración `00:00:00.0000001`.

### PU-249. Ignorar poder especial al contar puntos restantes

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolveBlocked_SpecialPower_DoesNotChangeRemainingPips(Block)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L91).
- **Datos:** `power=Block`
- **Precondiciones:** Jugador 1 conserva 0-6 con poder Block y 10 puntos; jugador 2 conserva 0-5 ordinaria y 20 puntos; ronda 1.
- **Postcondiciones:** Se conserva el poder en la mano capturada y no se modifican los jugadores.
- **Resultado esperado:** Ganador=2; suma restante 11 concede premio 10; marcadores proyectados 10 y 30; puntos originales siguen 10 y 20.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a2ea6561-d157-aaf2-2538-39461f6bd513`, duración `00:00:00.0000001`.

### PU-250. Ignorar poder especial al contar puntos restantes

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolveBlocked_SpecialPower_DoesNotChangeRemainingPips(DoublePoints)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L91).
- **Datos:** `power=DoublePoints`
- **Precondiciones:** Jugador 1 conserva 0-6 con poder DoublePoints y 10 puntos; jugador 2 conserva 0-5 ordinaria y 20 puntos; ronda 1.
- **Postcondiciones:** Se conserva el poder en la mano capturada y no se modifican los jugadores.
- **Resultado esperado:** Ganador=2; suma restante 11 concede premio 10; marcadores proyectados 10 y 30; puntos originales siguen 10 y 20.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `517d0cac-e2dc-a198-e319-a5fb090ddbc7`, duración `00:00:00.0000001`.

### PU-251. Ignorar poder especial al contar puntos restantes

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolveBlocked_SpecialPower_DoesNotChangeRemainingPips(None)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L91).
- **Datos:** `power=None`
- **Precondiciones:** Jugador 1 conserva 0-6 con poder None y 10 puntos; jugador 2 conserva 0-5 ordinaria y 20 puntos; ronda 1.
- **Postcondiciones:** Se conserva el poder en la mano capturada y no se modifican los jugadores.
- **Resultado esperado:** Ganador=2; suma restante 11 concede premio 10; marcadores proyectados 10 y 30; puntos originales siguen 10 y 20.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `aa3f8174-cbbc-7bdd-666c-0f37ebfdcc5f`, duración `00:00:00.0010000`.

### PU-252. Rechazar modificación de colección del resumen

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_CollectionMutation_IsRejected(0)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L145).
- **Datos:** `collection=0`
- **Precondiciones:** Cierre válido con suma restante 7; intento de vaciar Scores mediante IDictionary.
- **Postcondiciones:** Las colecciones del resumen mantienen su contenido.
- **Resultado esperado:** NotSupportedException; dos marcadores, dos manos registradas y una ficha en la mano del jugador 2.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `db63e9a8-3613-6ac8-6929-ce027051af6c`, duración `00:00:00.0020000`.

### PU-253. Rechazar modificación de colección del resumen

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_CollectionMutation_IsRejected(1)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L145).
- **Datos:** `collection=1`
- **Precondiciones:** Cierre válido con suma restante 7; intento de vaciar RemainingHands mediante IDictionary.
- **Postcondiciones:** Las colecciones del resumen mantienen su contenido.
- **Resultado esperado:** NotSupportedException; dos marcadores, dos manos registradas y una ficha en la mano del jugador 2.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `4d315380-2ec8-0a59-20ba-87face741048`, duración `00:00:00.0000001`.

### PU-254. Rechazar modificación de colección del resumen

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_CollectionMutation_IsRejected(2)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L145).
- **Datos:** `collection=2`
- **Precondiciones:** Cierre válido con suma restante 7; intento de vaciar la lista de fichas del jugador 2 mediante IList.
- **Postcondiciones:** Las colecciones del resumen mantienen su contenido.
- **Resultado esperado:** NotSupportedException; dos marcadores, dos manos registradas y una ficha en la mano del jugador 2.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `06ea5684-34c7-e766-1ff7-e16408ea5ee2`, duración `00:00:00.0000001`.

### PU-255. Redondear premio por última ficha sin aplicar puntos

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_RemainingPips_ProjectsRoundedAwardWithoutMutation(0,0)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L23).
- **Datos:** `remainingPips=0; awardedPoints=0`
- **Precondiciones:** Ronda 3; ganador 1 sin fichas y con 20 puntos; jugador 2 con 40 puntos y suma restante 0.
- **Postcondiciones:** Los jugadores conservan sus datos originales; el resumen captura mano vacía del ganador y copia de la mano del rival.
- **Resultado esperado:** WinnerId=1; premio=0; marcadores proyectados 20 y 40; RoundNumber=3.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `00e667ac-9ba9-c1d6-1eaa-7dde61822be2`, duración `00:00:00.0010000`.

### PU-256. Redondear premio por última ficha sin aplicar puntos

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_RemainingPips_ProjectsRoundedAwardWithoutMutation(1,0)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L23).
- **Datos:** `remainingPips=1; awardedPoints=0`
- **Precondiciones:** Ronda 3; ganador 1 sin fichas y con 20 puntos; jugador 2 con 40 puntos y suma restante 1.
- **Postcondiciones:** Los jugadores conservan sus datos originales; el resumen captura mano vacía del ganador y copia de la mano del rival.
- **Resultado esperado:** WinnerId=1; premio=0; marcadores proyectados 20 y 40; RoundNumber=3.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `02bcda98-8215-eeb2-7902-ff95719a0825`, duración `00:00:00.0000001`.

### PU-257. Redondear premio por última ficha sin aplicar puntos

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_RemainingPips_ProjectsRoundedAwardWithoutMutation(10,10)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L23).
- **Datos:** `remainingPips=10; awardedPoints=10`
- **Precondiciones:** Ronda 3; ganador 1 sin fichas y con 20 puntos; jugador 2 con 40 puntos y suma restante 10.
- **Postcondiciones:** Los jugadores conservan sus datos originales; el resumen captura mano vacía del ganador y copia de la mano del rival.
- **Resultado esperado:** WinnerId=1; premio=10; marcadores proyectados 30 y 40; RoundNumber=3.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f515a27b-586a-3ede-bcdb-e5459cc6f7a8`, duración `00:00:00.0000001`.

### PU-258. Redondear premio por última ficha sin aplicar puntos

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_RemainingPips_ProjectsRoundedAwardWithoutMutation(2,0)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L23).
- **Datos:** `remainingPips=2; awardedPoints=0`
- **Precondiciones:** Ronda 3; ganador 1 sin fichas y con 20 puntos; jugador 2 con 40 puntos y suma restante 2.
- **Postcondiciones:** Los jugadores conservan sus datos originales; el resumen captura mano vacía del ganador y copia de la mano del rival.
- **Resultado esperado:** WinnerId=1; premio=0; marcadores proyectados 20 y 40; RoundNumber=3.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `34cbaa54-acea-64c3-7bd8-f9e22ca5ee7b`, duración `00:00:00.0000001`.

### PU-259. Redondear premio por última ficha sin aplicar puntos

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_RemainingPips_ProjectsRoundedAwardWithoutMutation(3,5)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L23).
- **Datos:** `remainingPips=3; awardedPoints=5`
- **Precondiciones:** Ronda 3; ganador 1 sin fichas y con 20 puntos; jugador 2 con 40 puntos y suma restante 3.
- **Postcondiciones:** Los jugadores conservan sus datos originales; el resumen captura mano vacía del ganador y copia de la mano del rival.
- **Resultado esperado:** WinnerId=1; premio=5; marcadores proyectados 25 y 40; RoundNumber=3.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `c568aa68-f8ad-2031-0e5a-78f6c102d659`, duración `00:00:00.0000001`.

### PU-260. Redondear premio por última ficha sin aplicar puntos

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_RemainingPips_ProjectsRoundedAwardWithoutMutation(4,5)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L23).
- **Datos:** `remainingPips=4; awardedPoints=5`
- **Precondiciones:** Ronda 3; ganador 1 sin fichas y con 20 puntos; jugador 2 con 40 puntos y suma restante 4.
- **Postcondiciones:** Los jugadores conservan sus datos originales; el resumen captura mano vacía del ganador y copia de la mano del rival.
- **Resultado esperado:** WinnerId=1; premio=5; marcadores proyectados 25 y 40; RoundNumber=3.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `74149feb-9dde-e45b-1df2-d88d68d326d1`, duración `00:00:00.0000001`.

### PU-261. Redondear premio por última ficha sin aplicar puntos

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_RemainingPips_ProjectsRoundedAwardWithoutMutation(5,5)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L23).
- **Datos:** `remainingPips=5; awardedPoints=5`
- **Precondiciones:** Ronda 3; ganador 1 sin fichas y con 20 puntos; jugador 2 con 40 puntos y suma restante 5.
- **Postcondiciones:** Los jugadores conservan sus datos originales; el resumen captura mano vacía del ganador y copia de la mano del rival.
- **Resultado esperado:** WinnerId=1; premio=5; marcadores proyectados 25 y 40; RoundNumber=3.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f0f7ba7c-5f01-8621-b17a-6fafe6be1cb9`, duración `00:00:00.0000001`.

### PU-262. Redondear premio por última ficha sin aplicar puntos

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_RemainingPips_ProjectsRoundedAwardWithoutMutation(53,55)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L23).
- **Datos:** `remainingPips=53; awardedPoints=55`
- **Precondiciones:** Ronda 3; ganador 1 sin fichas y con 20 puntos; jugador 2 con 40 puntos y suma restante 53.
- **Postcondiciones:** Los jugadores conservan sus datos originales; el resumen captura mano vacía del ganador y copia de la mano del rival.
- **Resultado esperado:** WinnerId=1; premio=55; marcadores proyectados 75 y 40; RoundNumber=3.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `1013b64e-d819-8c76-a56a-76d9841b6d89`, duración `00:00:00.0000001`.

### PU-263. Redondear premio por última ficha sin aplicar puntos

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_RemainingPips_ProjectsRoundedAwardWithoutMutation(6,5)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L23).
- **Datos:** `remainingPips=6; awardedPoints=5`
- **Precondiciones:** Ronda 3; ganador 1 sin fichas y con 20 puntos; jugador 2 con 40 puntos y suma restante 6.
- **Postcondiciones:** Los jugadores conservan sus datos originales; el resumen captura mano vacía del ganador y copia de la mano del rival.
- **Resultado esperado:** WinnerId=1; premio=5; marcadores proyectados 25 y 40; RoundNumber=3.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `de7d9306-de8b-eb2a-cb4d-29f639665dea`, duración `00:00:00.0000001`.

### PU-264. Redondear premio por última ficha sin aplicar puntos

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_RemainingPips_ProjectsRoundedAwardWithoutMutation(7,5)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L23).
- **Datos:** `remainingPips=7; awardedPoints=5`
- **Precondiciones:** Ronda 3; ganador 1 sin fichas y con 20 puntos; jugador 2 con 40 puntos y suma restante 7.
- **Postcondiciones:** Los jugadores conservan sus datos originales; el resumen captura mano vacía del ganador y copia de la mano del rival.
- **Resultado esperado:** WinnerId=1; premio=5; marcadores proyectados 25 y 40; RoundNumber=3.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `7fa41518-b12c-dbcd-54dc-7ad58b58a6e2`, duración `00:00:00.0000001`.

### PU-265. Redondear premio por última ficha sin aplicar puntos

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_RemainingPips_ProjectsRoundedAwardWithoutMutation(8,10)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L23).
- **Datos:** `remainingPips=8; awardedPoints=10`
- **Precondiciones:** Ronda 3; ganador 1 sin fichas y con 20 puntos; jugador 2 con 40 puntos y suma restante 8.
- **Postcondiciones:** Los jugadores conservan sus datos originales; el resumen captura mano vacía del ganador y copia de la mano del rival.
- **Resultado esperado:** WinnerId=1; premio=10; marcadores proyectados 30 y 40; RoundNumber=3.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `02815103-a696-f7f7-db3f-3a9db6062219`, duración `00:00:00.0000001`.

### PU-266. Redondear premio por última ficha sin aplicar puntos

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_RemainingPips_ProjectsRoundedAwardWithoutMutation(9,10)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L23).
- **Datos:** `remainingPips=9; awardedPoints=10`
- **Precondiciones:** Ronda 3; ganador 1 sin fichas y con 20 puntos; jugador 2 con 40 puntos y suma restante 9.
- **Postcondiciones:** Los jugadores conservan sus datos originales; el resumen captura mano vacía del ganador y copia de la mano del rival.
- **Resultado esperado:** WinnerId=1; premio=10; marcadores proyectados 30 y 40; RoundNumber=3.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `4aa17eaa-4641-d026-e52f-ea5d7b6f01c9`, duración `00:00:00.0000001`.

### PU-267. Conservar resumen después de modificar fuentes

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_SourceChanges_PreservesRoundSnapshot`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L117).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** Resumen de ronda 5 con ganador 1, suma restante 7 y marcadores previos 20 y 40.
- **Postcondiciones:** Se cambian puntos a 500 y 800, se vacía mano del rival y lista de jugadores; el resumen no cambia.
- **Resultado esperado:** Ronda=5; ganador=1; premio=5; marcadores 25 y 40; rival conserva una ficha de siete puntos en el snapshot.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `3a85e0b0-fe38-f893-3a3f-bf2d9ba5abe9`, duración `00:00:00.0000001`.

### PU-268. Rechazar ganador ajeno a la ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_UnknownWinner_RejectsWithoutMutation(-1)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L252).
- **Datos:** `winnerId=-1`
- **Precondiciones:** Dos participantes válidos con IDs 1 y 2; winnerId=-1; jugador 1 sin fichas.
- **Postcondiciones:** No cambia el estado de los jugadores.
- **Resultado esperado:** MatchRuleException con Issue=PlayerNotInMatch.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `47d3e700-d18d-28a0-6496-0e4aece8c22c`, duración `00:00:00.0000001`.

### PU-269. Rechazar ganador ajeno a la ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_UnknownWinner_RejectsWithoutMutation(0)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L252).
- **Datos:** `winnerId=0`
- **Precondiciones:** Dos participantes válidos con IDs 1 y 2; winnerId=0; jugador 1 sin fichas.
- **Postcondiciones:** No cambia el estado de los jugadores.
- **Resultado esperado:** MatchRuleException con Issue=PlayerNotInMatch.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `619ac783-fd7d-972f-7d51-0da076f5410c`, duración `00:00:00.0000001`.

### PU-270. Rechazar ganador ajeno a la ronda

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_UnknownWinner_RejectsWithoutMutation(99)`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L252).
- **Datos:** `winnerId=99`
- **Precondiciones:** Dos participantes válidos con IDs 1 y 2; winnerId=99; jugador 1 sin fichas.
- **Postcondiciones:** No cambia el estado de los jugadores.
- **Resultado esperado:** MatchRuleException con Issue=PlayerNotInMatch.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `3bb72f74-1749-0caa-54bb-cf57f9013a13`, duración `00:00:00.0000001`.

### PU-271. Rechazar cierre por salida con mano no vacía

- **Clase:** `DominoAllFives.Server.Tests.RoundResolutionTests`.
- **Caso ejecutable:** `ResolvePlayedOut_WinnerStillHasTiles_RejectsWithoutMutation`.
- **Origen:** [RoundResolutionTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundResolutionTests.cs#L274).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** Dos jugadores conservan fichas; se solicita ganador 1 por última ficha.
- **Postcondiciones:** No cambia el estado de los jugadores.
- **Resultado esperado:** InvalidOperationException.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8602841b-4c45-4f48-bac5-f246131f034e`, duración `00:00:00.0000001`.

### PU-272. Rechazar identificador inválido de cola

- **Clase:** `DominoAllFives.Server.Tests.MatchUpdateQueueTests`.
- **Caso ejecutable:** `Constructor_InvalidMatchId_ReportsArgument(-1)`.
- **Origen:** [MatchUpdateQueueTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchUpdateQueueTests.cs#L15).
- **Datos:** Argumentos de esta ejecución: `(-1)`.
- **Precondiciones:** Se intenta crear una cola con el identificador indicado.
- **Postcondiciones:** No se crea una cola utilizable.
- **Resultado esperado:** ArgumentOutOfRangeException con ParamName matchId.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `3b48016f-1852-c49b-31e0-9a651fba8251`, duración `00:00:00.0000001`.

### PU-273. Rechazar identificador inválido de cola

- **Clase:** `DominoAllFives.Server.Tests.MatchUpdateQueueTests`.
- **Caso ejecutable:** `Constructor_InvalidMatchId_ReportsArgument(0)`.
- **Origen:** [MatchUpdateQueueTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchUpdateQueueTests.cs#L15).
- **Datos:** Argumentos de esta ejecución: `(0)`.
- **Precondiciones:** Se intenta crear una cola con el identificador indicado.
- **Postcondiciones:** No se crea una cola utilizable.
- **Resultado esperado:** ArgumentOutOfRangeException con ParamName matchId.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `1cc6cc03-c497-4cfe-ecc3-3d008a4bed31`, duración `00:00:00.0000001`.

### PU-274. Cerrar el registro después del resultado terminal

- **Clase:** `DominoAllFives.Server.Tests.MatchUpdateQueueTests`.
- **Caso ejecutable:** `Enqueue_AfterTerminalUpdate_RejectsFurtherChanges`.
- **Origen:** [MatchUpdateQueueTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchUpdateQueueTests.cs#L195).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** Cola de partida 1 con snapshot terminal de versión 1; se intenta agregar versión 2.
- **Postcondiciones:** Solo se consume el terminal original; la cola vacía no vuelve a activarse.
- **Resultado esperado:** InvalidOperationException; terminal original, sin más elementos ni nueva activación.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `129257bc-8997-676c-023c-d8d5f3c1acc9`, duración `00:00:00.0010000`.

### PU-275. Rechazar versión duplicada

- **Clase:** `DominoAllFives.Server.Tests.MatchUpdateQueueTests`.
- **Caso ejecutable:** `Enqueue_DuplicateVersion_KeepsOnlyOriginalUpdate`.
- **Origen:** [MatchUpdateQueueTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchUpdateQueueTests.cs#L166).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** Cola de partida 1 con versión 1 registrada; se intenta registrar otra versión 1.
- **Postcondiciones:** Se conserva exactamente el snapshot original.
- **Resultado esperado:** InvalidOperationException, identidad original y cola vacía después de consumirla.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `e53f15c8-5acf-0f1d-1c12-d3fdb87ef4c8`, duración `00:00:00.0000001`.

### PU-276. Rechazar snapshot inválido

- **Clase:** `DominoAllFives.Server.Tests.MatchUpdateQueueTests`.
- **Caso ejecutable:** `Enqueue_InvalidSnapshot_RejectsWithoutScheduling(0,System.ArgumentNullException)`.
- **Origen:** [MatchUpdateQueueTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchUpdateQueueTests.cs#L97).
- **Datos:** Argumentos de esta ejecución: `(0,System.ArgumentNullException)`.
- **Precondiciones:** Cola vacía de partida 1. Actualización null.
- **Postcondiciones:** No se registra trabajo ni se adquiere consumidor.
- **Resultado esperado:** ArgumentNullException y TryStartPublishing false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `1542c86b-7b69-e589-8747-c5a1c049ef0c`, duración `00:00:00.0000001`.

### PU-277. Rechazar snapshot inválido

- **Clase:** `DominoAllFives.Server.Tests.MatchUpdateQueueTests`.
- **Caso ejecutable:** `Enqueue_InvalidSnapshot_RejectsWithoutScheduling(1,System.ArgumentException)`.
- **Origen:** [MatchUpdateQueueTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchUpdateQueueTests.cs#L97).
- **Datos:** Argumentos de esta ejecución: `(1,System.ArgumentException)`.
- **Precondiciones:** Cola vacía de partida 1. Actualización con View null.
- **Postcondiciones:** No se registra trabajo ni se adquiere consumidor.
- **Resultado esperado:** ArgumentException y TryStartPublishing false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `b441a5de-8783-7c05-8b9a-b6ab26e4e0a5`, duración `00:00:00.0000001`.

### PU-278. Rechazar snapshot inválido

- **Clase:** `DominoAllFives.Server.Tests.MatchUpdateQueueTests`.
- **Caso ejecutable:** `Enqueue_InvalidSnapshot_RejectsWithoutScheduling(2,System.ArgumentException)`.
- **Origen:** [MatchUpdateQueueTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchUpdateQueueTests.cs#L97).
- **Datos:** Argumentos de esta ejecución: `(2,System.ArgumentException)`.
- **Precondiciones:** Cola vacía de partida 1. Actualización de versión 1 con MatchId 2.
- **Postcondiciones:** No se registra trabajo ni se adquiere consumidor.
- **Resultado esperado:** ArgumentException y TryStartPublishing false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `7d474bb6-2746-4490-bc4d-97fd01449145`, duración `00:00:00.0000001`.

### PU-279. Rechazar snapshot inválido

- **Clase:** `DominoAllFives.Server.Tests.MatchUpdateQueueTests`.
- **Caso ejecutable:** `Enqueue_InvalidSnapshot_RejectsWithoutScheduling(3,System.ArgumentException)`.
- **Origen:** [MatchUpdateQueueTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchUpdateQueueTests.cs#L97).
- **Datos:** Argumentos de esta ejecución: `(3,System.ArgumentException)`.
- **Precondiciones:** Cola vacía de partida 1. Actualización de partida 1, versión 1, con HasStateChange false.
- **Postcondiciones:** No se registra trabajo ni se adquiere consumidor.
- **Resultado esperado:** ArgumentException y TryStartPublishing false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `9343b49d-1915-30e8-d6ab-b4074106ba9a`, duración `00:00:00.0000001`.

### PU-280. Rechazar salto de versión sin avanzar la secuencia

- **Clase:** `DominoAllFives.Server.Tests.MatchUpdateQueueTests`.
- **Caso ejecutable:** `Enqueue_NonConsecutiveVersion_PreservesExpectedVersion(-1L)`.
- **Origen:** [MatchUpdateQueueTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchUpdateQueueTests.cs#L139).
- **Datos:** Argumentos de esta ejecución: `(-1L)`.
- **Precondiciones:** Cola nueva de partida 1; se intenta registrar la versión indicada y después la versión válida 1.
- **Postcondiciones:** La versión inválida no altera la secuencia; la versión 1 se consume con su identidad original.
- **Resultado esperado:** InvalidOperationException para la versión indicada; después se acepta y consume el snapshot 1.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `bc8b5465-3e41-5ff3-5c71-657bcdd9822d`, duración `00:00:00.0000001`.

### PU-281. Rechazar salto de versión sin avanzar la secuencia

- **Clase:** `DominoAllFives.Server.Tests.MatchUpdateQueueTests`.
- **Caso ejecutable:** `Enqueue_NonConsecutiveVersion_PreservesExpectedVersion(0L)`.
- **Origen:** [MatchUpdateQueueTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchUpdateQueueTests.cs#L139).
- **Datos:** Argumentos de esta ejecución: `(0L)`.
- **Precondiciones:** Cola nueva de partida 1; se intenta registrar la versión indicada y después la versión válida 1.
- **Postcondiciones:** La versión inválida no altera la secuencia; la versión 1 se consume con su identidad original.
- **Resultado esperado:** InvalidOperationException para la versión indicada; después se acepta y consume el snapshot 1.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f18b5f54-0cfc-7c31-bc51-d0c6e6348c6d`, duración `00:00:00.0000001`.

### PU-282. Rechazar salto de versión sin avanzar la secuencia

- **Clase:** `DominoAllFives.Server.Tests.MatchUpdateQueueTests`.
- **Caso ejecutable:** `Enqueue_NonConsecutiveVersion_PreservesExpectedVersion(2L)`.
- **Origen:** [MatchUpdateQueueTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchUpdateQueueTests.cs#L139).
- **Datos:** Argumentos de esta ejecución: `(2L)`.
- **Precondiciones:** Cola nueva de partida 1; se intenta registrar la versión indicada y después la versión válida 1.
- **Postcondiciones:** La versión inválida no altera la secuencia; la versión 1 se consume con su identidad original.
- **Resultado esperado:** InvalidOperationException para la versión indicada; después se acepta y consume el snapshot 1.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `48741a3c-1fbc-98f2-8a2c-d1091c22f6e7`, duración `00:00:00.0000001`.

### PU-283. Mantener colas independientes por partida

- **Clase:** `DominoAllFives.Server.Tests.MatchUpdateQueueTests`.
- **Caso ejecutable:** `TryDequeue_DifferentMatches_PreservesIndependentQueues`.
- **Origen:** [MatchUpdateQueueTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchUpdateQueueTests.cs#L291).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** Dos colas reales de partidas 1 y 2 con snapshot versión 1 de su propia partida y consumidor adquirido.
- **Postcondiciones:** Cada cola entrega exclusivamente su propio snapshot.
- **Resultado esperado:** Identidad original de ambos snapshots, sin cruce entre partidas.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `fbea2be7-ac04-c495-b5b3-15fc99108ae0`, duración `00:00:00.0000001`.

### PU-284. Conservar datos sin consumidor adquirido

- **Clase:** `DominoAllFives.Server.Tests.MatchUpdateQueueTests`.
- **Caso ejecutable:** `TryDequeue_WithoutConsumer_KeepsPendingUpdate`.
- **Origen:** [MatchUpdateQueueTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchUpdateQueueTests.cs#L48).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** Cola de partida 1 con snapshot 1; todavía no se adquirió consumidor.
- **Postcondiciones:** El intento inicial no extrae datos; después de adquirir consumidor se entrega el snapshot original.
- **Resultado esperado:** False y null antes de la adquisición; adquisición true y consumo true con el snapshot original.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8dc828f8-bb00-d7bc-a66b-3770966b09f5`, duración `00:00:00.0000001`.

### PU-285. Incorporar trabajo al consumidor activo

- **Clase:** `DominoAllFives.Server.Tests.MatchUpdateQueueTests`.
- **Caso ejecutable:** `TryStartPublishing_ActiveConsumer_DrainsNewWorkWithoutAnotherConsumer`.
- **Origen:** [MatchUpdateQueueTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchUpdateQueueTests.cs#L248).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** Consumidor adquirido tras versión 1; se consume esa versión sin consultar aún el final de la cola.
- **Postcondiciones:** La versión 2 agregada se entrega por el mismo consumidor.
- **Resultado esperado:** Nueva adquisición false; consumo true con identidad del snapshot 2.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `2e151a30-0f43-77ec-c313-f830ff85e7a1`, duración `00:00:00.0000001`.

### PU-286. Reactivar una cola drenada

- **Clase:** `DominoAllFives.Server.Tests.MatchUpdateQueueTests`.
- **Caso ejecutable:** `TryStartPublishing_AfterDrain_AcquiresNewWork`.
- **Origen:** [MatchUpdateQueueTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchUpdateQueueTests.cs#L227).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** Versión 1 consumida y fin de cola consultado; se prepara snapshot versión 2.
- **Postcondiciones:** El nuevo trabajo permite adquirir otro consumidor y se entrega una vez.
- **Resultado esperado:** Adquisición true, consumo true y snapshot original 2.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `b2d7cd70-fa84-bef4-4593-520a72693261`, duración `00:00:00.0000001`.

### PU-287. No activar una cola vacía

- **Clase:** `DominoAllFives.Server.Tests.MatchUpdateQueueTests`.
- **Caso ejecutable:** `TryStartPublishing_EmptyQueue_DoesNotAcquireConsumer`.
- **Origen:** [MatchUpdateQueueTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchUpdateQueueTests.cs#L33).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** Cola nueva de partida 1 sin snapshots.
- **Postcondiciones:** No se adquiere consumidor ni se extraen datos.
- **Resultado esperado:** Adquisición false, extracción false y actualización null.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `94a9def8-ea1e-96c0-a9af-1e9d7bb8f0d4`, duración `00:00:00.0000001`.

### PU-288. Drenar en orden aunque active una actualización posterior

- **Clase:** `DominoAllFives.Server.Tests.MatchUpdateQueueTests`.
- **Caso ejecutable:** `TryStartPublishing_LaterUpdateActivatesQueue_PreservesCommittedOrder`.
- **Origen:** [MatchUpdateQueueTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchUpdateQueueTests.cs#L67).
- **Datos:** Sin parámetros; preparación descrita abajo.
- **Precondiciones:** Se registran snapshot 1 y terminal 2 antes de activar mediante la referencia de publicación del terminal.
- **Postcondiciones:** Se entregan 1 y 2 en ese orden; un intento tardío desde 1 no recrea trabajo.
- **Resultado esperado:** Adquisición inicial true; ambos snapshots con identidad y orden originales; fin de cola false/null y activación tardía false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `31986834-173c-5483-89e6-63c2d7381e8d`, duración `00:00:00.0000001`.

### PU-289. Conservar callback sin respuesta

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `CallbackContract_Operation_ReturnsVoidOneWay("OnMatchChanged")`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L126).
- **Datos:** Argumentos exactos de esta ejecución: `("OnMatchChanged")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchCallback mediante reflexión.
- **Postcondiciones:** El contrato se conserva intacto.
- **Resultado esperado:** Retorno void e IsOneWay true.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f20e7711-c8e6-1b00-2c28-28026515cec0`, duración `00:00:00.0010000`.

### PU-290. Conservar callback sin respuesta

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `CallbackContract_Operation_ReturnsVoidOneWay("OnMatchFinished")`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L126).
- **Datos:** Argumentos exactos de esta ejecución: `("OnMatchFinished")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchCallback mediante reflexión.
- **Postcondiciones:** El contrato se conserva intacto.
- **Resultado esperado:** Retorno void e IsOneWay true.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `79d11079-f317-636b-d0d0-06f2786b2fe7`, duración `00:00:00.0000001`.

### PU-291. Conservar callback sin respuesta

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `CallbackContract_Operation_ReturnsVoidOneWay("OnPrivateHandChanged")`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L126).
- **Datos:** Argumentos exactos de esta ejecución: `("OnPrivateHandChanged")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchCallback mediante reflexión.
- **Postcondiciones:** El contrato se conserva intacto.
- **Resultado esperado:** Retorno void e IsOneWay true.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `d2bf9e2d-9834-aaca-ebd0-0808b6579099`, duración `00:00:00.0000001`.

### PU-292. Conservar callback sin respuesta

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `CallbackContract_Operation_ReturnsVoidOneWay("OnRoundFinished")`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L126).
- **Datos:** Argumentos exactos de esta ejecución: `("OnRoundFinished")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchCallback mediante reflexión.
- **Postcondiciones:** El contrato se conserva intacto.
- **Resultado esperado:** Retorno void e IsOneWay true.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `7db1baba-1ac1-f29a-dd78-df734462ba04`, duración `00:00:00.0000001`.

### PU-293. Declarar todos los valores de enumeración

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `DataContract_Enum_MarksEveryValue(DominoAllFives.Contracts.Gameplay.BoardEnd)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L50).
- **Datos:** Argumentos exactos de esta ejecución: `(DominoAllFives.Contracts.Gameplay.BoardEnd)`.
- **Precondiciones:** Se inspecciona la enumeración concreta indicada en los datos mediante reflexión.
- **Postcondiciones:** No se modifica el contrato ni sus valores.
- **Resultado esperado:** DataContract presente y EnumMember en cada valor declarado.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a6435edf-b455-10f8-3a93-ad8c195dbf55`, duración `00:00:00.0000001`.

### PU-294. Declarar todos los valores de enumeración

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `DataContract_Enum_MarksEveryValue(DominoAllFives.Contracts.Gameplay.MatchIssue)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L50).
- **Datos:** Argumentos exactos de esta ejecución: `(DominoAllFives.Contracts.Gameplay.MatchIssue)`.
- **Precondiciones:** Se inspecciona la enumeración concreta indicada en los datos mediante reflexión.
- **Postcondiciones:** No se modifica el contrato ni sus valores.
- **Resultado esperado:** DataContract presente y EnumMember en cada valor declarado.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `4b9f93fa-fe73-f2f5-ee73-5db938bcf6b2`, duración `00:00:00.0000001`.

### PU-295. Declarar todos los valores de enumeración

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `DataContract_Enum_MarksEveryValue(DominoAllFives.Contracts.Gameplay.MatchStatus)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L50).
- **Datos:** Argumentos exactos de esta ejecución: `(DominoAllFives.Contracts.Gameplay.MatchStatus)`.
- **Precondiciones:** Se inspecciona la enumeración concreta indicada en los datos mediante reflexión.
- **Postcondiciones:** No se modifica el contrato ni sus valores.
- **Resultado esperado:** DataContract presente y EnumMember en cada valor declarado.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `332fec62-28d6-132a-18ae-059eca46e589`, duración `00:00:00.0000001`.

### PU-296. Declarar todos los valores de enumeración

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `DataContract_Enum_MarksEveryValue(DominoAllFives.Contracts.Gameplay.SpecialPower)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L50).
- **Datos:** Argumentos exactos de esta ejecución: `(DominoAllFives.Contracts.Gameplay.SpecialPower)`.
- **Precondiciones:** Se inspecciona la enumeración concreta indicada en los datos mediante reflexión.
- **Postcondiciones:** No se modifica el contrato ni sus valores.
- **Resultado esperado:** DataContract presente y EnumMember en cada valor declarado.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f0073fb8-dfd6-d9fd-8197-ff04449ddd75`, duración `00:00:00.0000001`.

### PU-297. Declarar modelo con miembros simples

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `DataContract_Model_DeclaresSimpleMembers(DominoAllFives.Contracts.Gameplay.DominoTile)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L27).
- **Datos:** Argumentos exactos de esta ejecución: `(DominoAllFives.Contracts.Gameplay.DominoTile)`.
- **Precondiciones:** Se inspecciona el tipo de modelo concreto indicado en los datos mediante reflexión.
- **Postcondiciones:** Los metadatos del modelo permanecen intactos.
- **Resultado esperado:** DataContract presente; cada propiedad pública tiene DataMember, Order -1 e IsRequired false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `576990ae-bdbf-b359-ff0e-587dded117df`, duración `00:00:00.0000001`.

### PU-298. Declarar modelo con miembros simples

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `DataContract_Model_DeclaresSimpleMembers(DominoAllFives.Contracts.Gameplay.MatchResult)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L27).
- **Datos:** Argumentos exactos de esta ejecución: `(DominoAllFives.Contracts.Gameplay.MatchResult)`.
- **Precondiciones:** Se inspecciona el tipo de modelo concreto indicado en los datos mediante reflexión.
- **Postcondiciones:** Los metadatos del modelo permanecen intactos.
- **Resultado esperado:** DataContract presente; cada propiedad pública tiene DataMember, Order -1 e IsRequired false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a52f13cb-de46-79fd-78a7-83f942c6f54b`, duración `00:00:00.0000001`.

### PU-299. Declarar modelo con miembros simples

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `DataContract_Model_DeclaresSimpleMembers(DominoAllFives.Contracts.Gameplay.MatchView)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L27).
- **Datos:** Argumentos exactos de esta ejecución: `(DominoAllFives.Contracts.Gameplay.MatchView)`.
- **Precondiciones:** Se inspecciona el tipo de modelo concreto indicado en los datos mediante reflexión.
- **Postcondiciones:** Los metadatos del modelo permanecen intactos.
- **Resultado esperado:** DataContract presente; cada propiedad pública tiene DataMember, Order -1 e IsRequired false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a570060e-9b82-d45d-3ecf-a4fdbe032e69`, duración `00:00:00.0000001`.

### PU-300. Declarar modelo con miembros simples

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `DataContract_Model_DeclaresSimpleMembers(DominoAllFives.Contracts.Gameplay.PlacedTile)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L27).
- **Datos:** Argumentos exactos de esta ejecución: `(DominoAllFives.Contracts.Gameplay.PlacedTile)`.
- **Precondiciones:** Se inspecciona el tipo de modelo concreto indicado en los datos mediante reflexión.
- **Postcondiciones:** Los metadatos del modelo permanecen intactos.
- **Resultado esperado:** DataContract presente; cada propiedad pública tiene DataMember, Order -1 e IsRequired false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `b3bcfeee-6d18-9e29-bba5-95410cf9599d`, duración `00:00:00.0000001`.

### PU-301. Declarar modelo con miembros simples

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `DataContract_Model_DeclaresSimpleMembers(DominoAllFives.Contracts.Gameplay.PlayerHand)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L27).
- **Datos:** Argumentos exactos de esta ejecución: `(DominoAllFives.Contracts.Gameplay.PlayerHand)`.
- **Precondiciones:** Se inspecciona el tipo de modelo concreto indicado en los datos mediante reflexión.
- **Postcondiciones:** Los metadatos del modelo permanecen intactos.
- **Resultado esperado:** DataContract presente; cada propiedad pública tiene DataMember, Order -1 e IsRequired false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `08b6a6ee-f83e-c658-3869-d8a570669372`, duración `00:00:00.0000001`.

### PU-302. Declarar modelo con miembros simples

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `DataContract_Model_DeclaresSimpleMembers(DominoAllFives.Contracts.Gameplay.PlayerScore)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L27).
- **Datos:** Argumentos exactos de esta ejecución: `(DominoAllFives.Contracts.Gameplay.PlayerScore)`.
- **Precondiciones:** Se inspecciona el tipo de modelo concreto indicado en los datos mediante reflexión.
- **Postcondiciones:** Los metadatos del modelo permanecen intactos.
- **Resultado esperado:** DataContract presente; cada propiedad pública tiene DataMember, Order -1 e IsRequired false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `2ac554f9-7fec-94e9-0e87-7ec5276aea0e`, duración `00:00:00.0000001`.

### PU-303. Declarar modelo con miembros simples

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `DataContract_Model_DeclaresSimpleMembers(DominoAllFives.Contracts.Gameplay.PlayScore)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L27).
- **Datos:** Argumentos exactos de esta ejecución: `(DominoAllFives.Contracts.Gameplay.PlayScore)`.
- **Precondiciones:** Se inspecciona el tipo de modelo concreto indicado en los datos mediante reflexión.
- **Postcondiciones:** Los metadatos del modelo permanecen intactos.
- **Resultado esperado:** DataContract presente; cada propiedad pública tiene DataMember, Order -1 e IsRequired false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ddbee649-d101-bbba-04bd-e516cb1d6bea`, duración `00:00:00.0000001`.

### PU-304. Declarar modelo con miembros simples

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `DataContract_Model_DeclaresSimpleMembers(DominoAllFives.Contracts.Gameplay.PublicBoard)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L27).
- **Datos:** Argumentos exactos de esta ejecución: `(DominoAllFives.Contracts.Gameplay.PublicBoard)`.
- **Precondiciones:** Se inspecciona el tipo de modelo concreto indicado en los datos mediante reflexión.
- **Postcondiciones:** Los metadatos del modelo permanecen intactos.
- **Resultado esperado:** DataContract presente; cada propiedad pública tiene DataMember, Order -1 e IsRequired false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f899adf8-1797-8ab0-29ab-3ef49ace4336`, duración `00:00:00.0000001`.

### PU-305. Declarar modelo con miembros simples

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `DataContract_Model_DeclaresSimpleMembers(DominoAllFives.Contracts.Gameplay.PublicEnd)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L27).
- **Datos:** Argumentos exactos de esta ejecución: `(DominoAllFives.Contracts.Gameplay.PublicEnd)`.
- **Precondiciones:** Se inspecciona el tipo de modelo concreto indicado en los datos mediante reflexión.
- **Postcondiciones:** Los metadatos del modelo permanecen intactos.
- **Resultado esperado:** DataContract presente; cada propiedad pública tiene DataMember, Order -1 e IsRequired false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `43b1bbdc-f12f-47f8-0bcd-fa342fe86557`, duración `00:00:00.0000001`.

### PU-306. Declarar modelo con miembros simples

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `DataContract_Model_DeclaresSimpleMembers(DominoAllFives.Contracts.Gameplay.RoundResult)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L27).
- **Datos:** Argumentos exactos de esta ejecución: `(DominoAllFives.Contracts.Gameplay.RoundResult)`.
- **Precondiciones:** Se inspecciona el tipo de modelo concreto indicado en los datos mediante reflexión.
- **Postcondiciones:** Los metadatos del modelo permanecen intactos.
- **Resultado esperado:** DataContract presente; cada propiedad pública tiene DataMember, Order -1 e IsRequired false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `feedec7e-5a6a-bcc4-2494-f50940667079`, duración `00:00:00.0000001`.

### PU-307. Conservar los faults de una operación

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `ServiceContract_Operation_DeclaresAccessAndMatchFaults("DrawTiles")`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L108).
- **Datos:** Argumentos exactos de esta ejecución: `("DrawTiles")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService del servidor mediante reflexión.
- **Postcondiciones:** Se inspeccionan únicamente los atributos declarados.
- **Resultado esperado:** Exactamente los tipos AccessIssue y MatchIssue, sin depender de su orden.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `e0c8aeee-6dc8-5dd3-3e7d-7af50de06f86`, duración `00:00:00.0000001`.

### PU-308. Conservar los faults de una operación

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `ServiceContract_Operation_DeclaresAccessAndMatchFaults("GetHand")`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L108).
- **Datos:** Argumentos exactos de esta ejecución: `("GetHand")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService del servidor mediante reflexión.
- **Postcondiciones:** Se inspeccionan únicamente los atributos declarados.
- **Resultado esperado:** Exactamente los tipos AccessIssue y MatchIssue, sin depender de su orden.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `23d08134-c4e1-8353-5642-3d49aaa9e6e8`, duración `00:00:00.0000001`.

### PU-309. Conservar los faults de una operación

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `ServiceContract_Operation_DeclaresAccessAndMatchFaults("GetMatch")`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L108).
- **Datos:** Argumentos exactos de esta ejecución: `("GetMatch")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService del servidor mediante reflexión.
- **Postcondiciones:** Se inspeccionan únicamente los atributos declarados.
- **Resultado esperado:** Exactamente los tipos AccessIssue y MatchIssue, sin depender de su orden.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `32d88804-83bc-a53f-f688-dce2f0171ea0`, duración `00:00:00.0000001`.

### PU-310. Conservar los faults de una operación

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `ServiceContract_Operation_DeclaresAccessAndMatchFaults("LeaveMatch")`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L108).
- **Datos:** Argumentos exactos de esta ejecución: `("LeaveMatch")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService del servidor mediante reflexión.
- **Postcondiciones:** Se inspeccionan únicamente los atributos declarados.
- **Resultado esperado:** Exactamente los tipos AccessIssue y MatchIssue, sin depender de su orden.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `37383818-f3ec-b8ae-eef8-360c0bb4d72a`, duración `00:00:00.0000001`.

### PU-311. Conservar los faults de una operación

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `ServiceContract_Operation_DeclaresAccessAndMatchFaults("OpenMatchSession")`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L108).
- **Datos:** Argumentos exactos de esta ejecución: `("OpenMatchSession")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService del servidor mediante reflexión.
- **Postcondiciones:** Se inspeccionan únicamente los atributos declarados.
- **Resultado esperado:** Exactamente los tipos AccessIssue y MatchIssue, sin depender de su orden.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `823aefad-1ae6-43aa-b522-c8d48c64094d`, duración `00:00:00.0010000`.

### PU-312. Conservar los faults de una operación

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `ServiceContract_Operation_DeclaresAccessAndMatchFaults("PassTurn")`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L108).
- **Datos:** Argumentos exactos de esta ejecución: `("PassTurn")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService del servidor mediante reflexión.
- **Postcondiciones:** Se inspeccionan únicamente los atributos declarados.
- **Resultado esperado:** Exactamente los tipos AccessIssue y MatchIssue, sin depender de su orden.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `22e1dd84-4e9c-c714-4dcd-f0c181a65e08`, duración `00:00:00.0000001`.

### PU-313. Conservar los faults de una operación

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `ServiceContract_Operation_DeclaresAccessAndMatchFaults("PlayTile")`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L108).
- **Datos:** Argumentos exactos de esta ejecución: `("PlayTile")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService del servidor mediante reflexión.
- **Postcondiciones:** Se inspeccionan únicamente los atributos declarados.
- **Resultado esperado:** Exactamente los tipos AccessIssue y MatchIssue, sin depender de su orden.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `164a5d27-05b0-03c6-33f1-b9a1bdf9b852`, duración `00:00:00.0000001`.

### PU-314. Conservar respuesta sin snapshot en comando publicado

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `ServiceContract_PublishedOperation_ReturnsVoidWithFaultReply("DrawTiles")`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L73).
- **Datos:** Argumentos exactos de esta ejecución: `("DrawTiles")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService del servidor mediante reflexión.
- **Postcondiciones:** La consulta de metadatos no modifica el contrato.
- **Resultado esperado:** Retorno void, IsOneWay false e IsInitiating false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `11537dbd-492f-054c-bc29-8dde4bc0f029`, duración `00:00:00.0000001`.

### PU-315. Conservar respuesta sin snapshot en comando publicado

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `ServiceContract_PublishedOperation_ReturnsVoidWithFaultReply("LeaveMatch")`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L73).
- **Datos:** Argumentos exactos de esta ejecución: `("LeaveMatch")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService del servidor mediante reflexión.
- **Postcondiciones:** La consulta de metadatos no modifica el contrato.
- **Resultado esperado:** Retorno void, IsOneWay false e IsInitiating false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `2a5c07f6-3e74-5d22-e54d-f81172d252c4`, duración `00:00:00.0000001`.

### PU-316. Conservar respuesta sin snapshot en comando publicado

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `ServiceContract_PublishedOperation_ReturnsVoidWithFaultReply("PassTurn")`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L73).
- **Datos:** Argumentos exactos de esta ejecución: `("PassTurn")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService del servidor mediante reflexión.
- **Postcondiciones:** La consulta de metadatos no modifica el contrato.
- **Resultado esperado:** Retorno void, IsOneWay false e IsInitiating false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `899f2f65-be0a-9200-cc17-0b82dfbb65c8`, duración `00:00:00.0000001`.

### PU-317. Conservar respuesta sin snapshot en comando publicado

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `ServiceContract_PublishedOperation_ReturnsVoidWithFaultReply("PlayTile")`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L73).
- **Datos:** Argumentos exactos de esta ejecución: `("PlayTile")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService del servidor mediante reflexión.
- **Postcondiciones:** La consulta de metadatos no modifica el contrato.
- **Resultado esperado:** Retorno void, IsOneWay false e IsInitiating false.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `4029ca3d-6feb-d934-0a9c-05c7242e17ba`, duración `00:00:00.0000001`.

### PU-318. Conservar el resultado de una consulta

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `ServiceContract_QueryOperation_ReturnsSnapshot("GetHand",DominoAllFives.Contracts.Gameplay.PlayerHand)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L89).
- **Datos:** Argumentos exactos de esta ejecución: `("GetHand",DominoAllFives.Contracts.Gameplay.PlayerHand)`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService del servidor mediante reflexión.
- **Postcondiciones:** No se altera el estado de contrato.
- **Resultado esperado:** Retorno exactamente del tipo indicado en los datos.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ff88e8af-7e6a-6307-53c9-431f99d7495e`, duración `00:00:00.0000001`.

### PU-319. Conservar el resultado de una consulta

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `ServiceContract_QueryOperation_ReturnsSnapshot("GetMatch",DominoAllFives.Contracts.Gameplay.MatchView)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L89).
- **Datos:** Argumentos exactos de esta ejecución: `("GetMatch",DominoAllFives.Contracts.Gameplay.MatchView)`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService del servidor mediante reflexión.
- **Postcondiciones:** No se altera el estado de contrato.
- **Resultado esperado:** Retorno exactamente del tipo indicado en los datos.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `e1ef0892-b490-8611-f017-6c0f6de4da28`, duración `00:00:00.0000001`.

### PU-320. Conservar el resultado de una consulta

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `ServiceContract_QueryOperation_ReturnsSnapshot("OpenMatchSession",DominoAllFives.Contracts.Gameplay.MatchView)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L89).
- **Datos:** Argumentos exactos de esta ejecución: `("OpenMatchSession",DominoAllFives.Contracts.Gameplay.MatchView)`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService del servidor mediante reflexión.
- **Postcondiciones:** No se altera el estado de contrato.
- **Resultado esperado:** Retorno exactamente del tipo indicado en los datos.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `17cdf363-ecc7-1bbc-4b2a-b85e575792c6`, duración `00:00:00.0000001`.

### PU-321. Mantener independencia de los contratos del servidor

- **Clase:** `DominoAllFives.Client.Tests.MatchProxyTests`.
- **Caso ejecutable:** `ClientAssemblies_GeneratedProxy_DoNotReferenceServerContracts`.
- **Origen:** [MatchProxyTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/MatchProxyTests.cs#L52).
- **Datos:** Sin parámetros; ensamblados del cliente compilados en Debug.
- **Precondiciones:** Se inspeccionan ensamblados de aplicación, pruebas, proxy y DominoTile del cliente.
- **Postcondiciones:** No se ejecutan servicios ni se modifica el estado de la aplicación.
- **Resultado esperado:** Proxy y DominoTile pertenecen al ensamblado de aplicación; aplicación y pruebas no referencian DominoAllFives.Contracts.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `703b04d2-91cd-09cf-a788-86364945c8c1`, duración `00:00:00.0010000`.

### PU-322. Alinear la firma de comando del cliente

- **Clase:** `DominoAllFives.Client.Tests.MatchProxyTests`.
- **Caso ejecutable:** `ClientCommand_PublicSignature_ExposesNoSnapshot("Draw")`.
- **Origen:** [MatchProxyTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/MatchProxyTests.cs#L40).
- **Datos:** Argumentos exactos de esta ejecución: `("Draw")`.
- **Precondiciones:** Se obtienen los métodos indicados de IMatchClient y MatchClient mediante reflexión.
- **Postcondiciones:** No se crea cliente ni canal remoto.
- **Resultado esperado:** Ambos retornos son void.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `d2f5ce8e-8ee3-fd58-4ce7-42f656eedb7d`, duración `00:00:00.0000001`.

### PU-323. Alinear la firma de comando del cliente

- **Clase:** `DominoAllFives.Client.Tests.MatchProxyTests`.
- **Caso ejecutable:** `ClientCommand_PublicSignature_ExposesNoSnapshot("Pass")`.
- **Origen:** [MatchProxyTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/MatchProxyTests.cs#L40).
- **Datos:** Argumentos exactos de esta ejecución: `("Pass")`.
- **Precondiciones:** Se obtienen los métodos indicados de IMatchClient y MatchClient mediante reflexión.
- **Postcondiciones:** No se crea cliente ni canal remoto.
- **Resultado esperado:** Ambos retornos son void.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `299ef9cc-9c2d-a4a4-9f97-f039206a1b70`, duración `00:00:00.0000001`.

### PU-324. Alinear la firma de comando del cliente

- **Clase:** `DominoAllFives.Client.Tests.MatchProxyTests`.
- **Caso ejecutable:** `ClientCommand_PublicSignature_ExposesNoSnapshot("Play")`.
- **Origen:** [MatchProxyTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/MatchProxyTests.cs#L40).
- **Datos:** Argumentos exactos de esta ejecución: `("Play")`.
- **Precondiciones:** Se obtienen los métodos indicados de IMatchClient y MatchClient mediante reflexión.
- **Postcondiciones:** No se crea cliente ni canal remoto.
- **Resultado esperado:** Ambos retornos son void.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `6e9312d4-021c-0101-36ca-eceaf68e037d`, duración `00:00:00.0000001`.

### PU-325. Conservar comando y faults del proxy generado

- **Clase:** `DominoAllFives.Client.Tests.MatchProxyTests`.
- **Caso ejecutable:** `GeneratedContract_PublishedOperation_ReturnsVoidWithFaultReply("DrawTiles")`.
- **Origen:** [MatchProxyTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/MatchProxyTests.cs#L19).
- **Datos:** Argumentos exactos de esta ejecución: `("DrawTiles")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService generado en el cliente.
- **Postcondiciones:** No se crea canal ni se ejecuta comunicación.
- **Resultado esperado:** Retorno void, IsOneWay false y faults AccessIssue y MatchIssue del propio proxy.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `bff95221-8596-24a0-5516-3d410dc397a3`, duración `00:00:00.0000001`.

### PU-326. Conservar comando y faults del proxy generado

- **Clase:** `DominoAllFives.Client.Tests.MatchProxyTests`.
- **Caso ejecutable:** `GeneratedContract_PublishedOperation_ReturnsVoidWithFaultReply("LeaveMatch")`.
- **Origen:** [MatchProxyTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/MatchProxyTests.cs#L19).
- **Datos:** Argumentos exactos de esta ejecución: `("LeaveMatch")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService generado en el cliente.
- **Postcondiciones:** No se crea canal ni se ejecuta comunicación.
- **Resultado esperado:** Retorno void, IsOneWay false y faults AccessIssue y MatchIssue del propio proxy.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `088b2643-e682-42ae-9eb4-1a15625b47e6`, duración `00:00:00.0010000`.

### PU-327. Conservar comando y faults del proxy generado

- **Clase:** `DominoAllFives.Client.Tests.MatchProxyTests`.
- **Caso ejecutable:** `GeneratedContract_PublishedOperation_ReturnsVoidWithFaultReply("PassTurn")`.
- **Origen:** [MatchProxyTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/MatchProxyTests.cs#L19).
- **Datos:** Argumentos exactos de esta ejecución: `("PassTurn")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService generado en el cliente.
- **Postcondiciones:** No se crea canal ni se ejecuta comunicación.
- **Resultado esperado:** Retorno void, IsOneWay false y faults AccessIssue y MatchIssue del propio proxy.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `bd82d036-badf-0437-4688-b639048f52cc`, duración `00:00:00.0000001`.

### PU-328. Conservar comando y faults del proxy generado

- **Clase:** `DominoAllFives.Client.Tests.MatchProxyTests`.
- **Caso ejecutable:** `GeneratedContract_PublishedOperation_ReturnsVoidWithFaultReply("PlayTile")`.
- **Origen:** [MatchProxyTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/MatchProxyTests.cs#L19).
- **Datos:** Argumentos exactos de esta ejecución: `("PlayTile")`.
- **Precondiciones:** Se obtiene el método indicado de IMatchService generado en el cliente.
- **Postcondiciones:** No se crea canal ni se ejecuta comunicación.
- **Resultado esperado:** Retorno void, IsOneWay false y faults AccessIssue y MatchIssue del propio proxy.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `8aa6c024-952c-3c40-1f52-9be0f9251f8f`, duración `00:00:00.0010000`.

### PU-329. Separar registros mutables de la copia

- **Clase:** `DominoAllFives.Server.Tests.BoardCopyTests`.
- **Caso ejecutable:** `Copy_ChangedMutableRecord_PreservesOriginalRecord(False)`.
- **Origen:** [BoardCopyTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/BoardCopyTests.cs#L70).
- **Datos:** Argumentos exactos de esta ejecución: `(False)`.
- **Precondiciones:** Tablero con doble 6-6 de bloqueo y su copia independiente. Se cambian ExposedValue y ConnectingValue de la primera colocación de la copia a 99.
- **Postcondiciones:** Solo los valores de la copia se sustituyen por 99.
- **Resultado esperado:** Captura completa del original idéntica a la anterior.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8180e7a6-0375-c242-fc0d-115205798200`, duración `00:00:00.0050000`.

### PU-330. Separar registros mutables de la copia

- **Clase:** `DominoAllFives.Server.Tests.BoardCopyTests`.
- **Caso ejecutable:** `Copy_ChangedMutableRecord_PreservesOriginalRecord(True)`.
- **Origen:** [BoardCopyTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/BoardCopyTests.cs#L70).
- **Datos:** Argumentos exactos de esta ejecución: `(True)`.
- **Precondiciones:** Tablero con doble 6-6 de bloqueo y su copia independiente. Se cambian Value y BlockedTurn del primer extremo de la copia a 99.
- **Postcondiciones:** Solo los valores de la copia se sustituyen por 99.
- **Resultado esperado:** Captura completa del original idéntica a la anterior.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `2bc731c0-68bf-7e77-3f9b-993cbd2a7677`, duración `00:00:00.0000001`.

### PU-331. Copiar tablero vacío

- **Clase:** `DominoAllFives.Server.Tests.BoardCopyTests`.
- **Caso ejecutable:** `Copy_EmptyBoard_ReturnsIndependentEmptyBoard`.
- **Origen:** [BoardCopyTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/BoardCopyTests.cs#L11).
- **Datos:** Sin parámetros; datos concretos descritos en Precondiciones.
- **Precondiciones:** Tablero nuevo sin fichas ni extremos.
- **Postcondiciones:** Se obtiene otra instancia sin alterar el original.
- **Resultado esperado:** Referencia distinta, cero fichas y cero extremos.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `c37a7a68-6e09-9a3d-1f9d-2c0112db0a26`, duración `00:00:00.0010000`.

### PU-332. Copiar campos del tablero y sus bloqueos

- **Clase:** `DominoAllFives.Server.Tests.BoardCopyTests`.
- **Caso ejecutable:** `Copy_ExistingBoard_PreservesEveryField(Block)`.
- **Origen:** [BoardCopyTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/BoardCopyTests.cs#L29).
- **Datos:** Argumentos exactos de esta ejecución: `(Block)`.
- **Precondiciones:** Tablero abierto con doble 6-6 y el poder indicado en los datos.
- **Postcondiciones:** La copia conserva colocaciones, extremos y puntuación por turno.
- **Resultado esperado:** Mismos IDs, orientación, valores conectores y expuestos, valores puntuables, turnos de bloqueo y marcas de apertura; puntuación idéntica en turnos 0 y 1.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `332c3390-0646-1bcb-5065-ab7fbf19c719`, duración `00:00:00.0000001`.

### PU-333. Copiar campos del tablero y sus bloqueos

- **Clase:** `DominoAllFives.Server.Tests.BoardCopyTests`.
- **Caso ejecutable:** `Copy_ExistingBoard_PreservesEveryField(DoublePoints)`.
- **Origen:** [BoardCopyTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/BoardCopyTests.cs#L29).
- **Datos:** Argumentos exactos de esta ejecución: `(DoublePoints)`.
- **Precondiciones:** Tablero abierto con doble 6-6 y el poder indicado en los datos.
- **Postcondiciones:** La copia conserva colocaciones, extremos y puntuación por turno.
- **Resultado esperado:** Mismos IDs, orientación, valores conectores y expuestos, valores puntuables, turnos de bloqueo y marcas de apertura; puntuación idéntica en turnos 0 y 1.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `e5ff7d52-f7ff-c193-60a9-b933493b9f60`, duración `00:00:00.0000001`.

### PU-334. Copiar campos del tablero y sus bloqueos

- **Clase:** `DominoAllFives.Server.Tests.BoardCopyTests`.
- **Caso ejecutable:** `Copy_ExistingBoard_PreservesEveryField(None)`.
- **Origen:** [BoardCopyTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/BoardCopyTests.cs#L29).
- **Datos:** Argumentos exactos de esta ejecución: `(None)`.
- **Precondiciones:** Tablero abierto con doble 6-6 y el poder indicado en los datos.
- **Postcondiciones:** La copia conserva colocaciones, extremos y puntuación por turno.
- **Resultado esperado:** Mismos IDs, orientación, valores conectores y expuestos, valores puntuables, turnos de bloqueo y marcas de apertura; puntuación idéntica en turnos 0 y 1.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f4c0732d-1da6-9647-bd03-675fe43ea2a1`, duración `00:00:00.0000001`.

### PU-335. Colocar sobre copia sin modificar origen

- **Clase:** `DominoAllFives.Server.Tests.BoardCopyTests`.
- **Caso ejecutable:** `Copy_PlacementOnCopy_PreservesOriginalBoard(Block)`.
- **Origen:** [BoardCopyTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/BoardCopyTests.cs#L50).
- **Datos:** Argumentos exactos de esta ejecución: `(Block)`.
- **Precondiciones:** Tablero con doble 6-6 y poder indicado; copia independiente y ficha 5-6 con bloqueo.
- **Postcondiciones:** La colocación derecha en turno 1 afecta solo la copia.
- **Resultado esperado:** Captura completa del original intacta y dos fichas en la copia.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `6acd994d-1e3b-9def-b961-0ce5ece08f6e`, duración `00:00:00.0000001`.

### PU-336. Colocar sobre copia sin modificar origen

- **Clase:** `DominoAllFives.Server.Tests.BoardCopyTests`.
- **Caso ejecutable:** `Copy_PlacementOnCopy_PreservesOriginalBoard(DoublePoints)`.
- **Origen:** [BoardCopyTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/BoardCopyTests.cs#L50).
- **Datos:** Argumentos exactos de esta ejecución: `(DoublePoints)`.
- **Precondiciones:** Tablero con doble 6-6 y poder indicado; copia independiente y ficha 5-6 con bloqueo.
- **Postcondiciones:** La colocación derecha en turno 1 afecta solo la copia.
- **Resultado esperado:** Captura completa del original intacta y dos fichas en la copia.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f7c40fa4-ddf5-668a-bfd7-45b8ac2a02e2`, duración `00:00:00.0000001`.

### PU-337. Colocar sobre copia sin modificar origen

- **Clase:** `DominoAllFives.Server.Tests.BoardCopyTests`.
- **Caso ejecutable:** `Copy_PlacementOnCopy_PreservesOriginalBoard(None)`.
- **Origen:** [BoardCopyTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/BoardCopyTests.cs#L50).
- **Datos:** Argumentos exactos de esta ejecución: `(None)`.
- **Precondiciones:** Tablero con doble 6-6 y poder indicado; copia independiente y ficha 5-6 con bloqueo.
- **Postcondiciones:** La colocación derecha en turno 1 afecta solo la copia.
- **Resultado esperado:** Captura completa del original intacta y dos fichas en la copia.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8bafdf2d-352f-f4f5-01af-e768bee64b77`, duración `00:00:00.0010000`.

### PU-338. Aplicar jugada preparada conservando identidad

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Play_PreparedPlacement_PreservesPlayerIdentityAndPreviousSnapshots(2)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L14).
- **Datos:** Argumentos exactos de esta ejecución: `(2)`.
- **Precondiciones:** Partida nueva con la cantidad de jugadores indicada y mazo fijo; referencias al jugador, tablero y vista de mano anteriores.
- **Postcondiciones:** Se coloca la ficha de salida sin alterar los objetos anteriores del tablero y la mano.
- **Resultado esperado:** Misma instancia de jugador; tablero previo vacío y vista previa con tamaño original; mano actual pierde una ficha, tablero tiene una, versión 1, turno 1 y pozo intacto.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `3d690f14-431a-518b-29c4-7281bcb1fc5a`, duración `00:00:00.0010000`.

### PU-339. Aplicar jugada preparada conservando identidad

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Play_PreparedPlacement_PreservesPlayerIdentityAndPreviousSnapshots(3)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L14).
- **Datos:** Argumentos exactos de esta ejecución: `(3)`.
- **Precondiciones:** Partida nueva con la cantidad de jugadores indicada y mazo fijo; referencias al jugador, tablero y vista de mano anteriores.
- **Postcondiciones:** Se coloca la ficha de salida sin alterar los objetos anteriores del tablero y la mano.
- **Resultado esperado:** Misma instancia de jugador; tablero previo vacío y vista previa con tamaño original; mano actual pierde una ficha, tablero tiene una, versión 1, turno 1 y pozo intacto.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `223cce5b-5fda-3eaa-b283-116aec4c172d`, duración `00:00:00.0000001`.

### PU-340. Aplicar jugada preparada conservando identidad

- **Clase:** `DominoAllFives.Server.Tests.MatchPreparationTests`.
- **Caso ejecutable:** `Play_PreparedPlacement_PreservesPlayerIdentityAndPreviousSnapshots(4)`.
- **Origen:** [MatchPreparationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchPreparationTests.cs#L14).
- **Datos:** Argumentos exactos de esta ejecución: `(4)`.
- **Precondiciones:** Partida nueva con la cantidad de jugadores indicada y mazo fijo; referencias al jugador, tablero y vista de mano anteriores.
- **Postcondiciones:** Se coloca la ficha de salida sin alterar los objetos anteriores del tablero y la mano.
- **Resultado esperado:** Misma instancia de jugador; tablero previo vacío y vista previa con tamaño original; mano actual pierde una ficha, tablero tiene una, versión 1, turno 1 y pozo intacto.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `4cdc9a6e-9eb2-1185-29c6-5f4ec485fdbd`, duración `00:00:00.0000001`.

### PU-341. Aplicar cierre preparado por bloqueo

- **Clase:** `DominoAllFives.Server.Tests.MatchRoundTests`.
- **Caso ejecutable:** `Pass_NextRound_PreservesPlayersAndLastPlay(109)`.
- **Origen:** [MatchRoundTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRoundTests.cs#L47).
- **Datos:** Argumentos exactos de esta ejecución: `(109)`.
- **Precondiciones:** Partida de dos jugadores, objetivo 250, escenario indicado con pozo vacío y sin movimientos; primer pase confirmado.
- **Postcondiciones:** El siguiente pase aplica la ronda nueva preservando las instancias y explicación de la última jugada.
- **Resultado esperado:** Mismos jugadores y LastPlay; siete fichas por jugador, ronda 2, turno 0 y versión incrementada una vez.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `4f2fbcdb-204a-4835-5e48-43dd5a8f1249`, duración `00:00:00.0010000`.

### PU-342. Aplicar cierre preparado por bloqueo

- **Clase:** `DominoAllFives.Server.Tests.MatchRoundTests`.
- **Caso ejecutable:** `Pass_NextRound_PreservesPlayersAndLastPlay(3951)`.
- **Origen:** [MatchRoundTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRoundTests.cs#L47).
- **Datos:** Argumentos exactos de esta ejecución: `(3951)`.
- **Precondiciones:** Partida de dos jugadores, objetivo 250, escenario indicado con pozo vacío y sin movimientos; primer pase confirmado.
- **Postcondiciones:** El siguiente pase aplica la ronda nueva preservando las instancias y explicación de la última jugada.
- **Resultado esperado:** Mismos jugadores y LastPlay; siete fichas por jugador, ronda 2, turno 0 y versión incrementada una vez.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `86134c5b-c6ad-8306-1684-bd641436036b`, duración `00:00:00.0020000`.

### PU-343. Completar partida por premio de ronda bloqueada

- **Clase:** `DominoAllFives.Server.Tests.MatchRoundTests`.
- **Caso ejecutable:** `Pass_RoundAwardReachesTarget_CompletesWithoutReplacingHands`.
- **Origen:** [MatchRoundTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRoundTests.cs#L76).
- **Datos:** Sin parámetros; datos concretos descritos en Precondiciones.
- **Precondiciones:** Escenario 109 con dos jugadores, objetivo 100; primer pase confirmado y ganador 2 con 80 puntos.
- **Postcondiciones:** El siguiente pase concede 20 puntos sin comenzar otro reparto.
- **Resultado esperado:** Jugador 2 con 100, fase Completed, ronda 1, pozo vacío, sin jugador actual, mismo tablero y contenido de mano; versión incrementada una vez.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `98a5a74d-4d66-d988-bad5-2f332be1fb08`, duración `00:00:00.0020000`.

### PU-344. Aplicar cierre preparado por última ficha

- **Clase:** `DominoAllFives.Server.Tests.MatchRoundTests`.
- **Caso ejecutable:** `Play_NextRound_PreservesPlayersAndPreviousBoard`.
- **Origen:** [MatchRoundTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRoundTests.cs#L13).
- **Datos:** Sin parámetros; datos concretos descritos en Precondiciones.
- **Precondiciones:** Partida de dos jugadores, objetivo 250, mazo fijo escenario 2 tras 13 acciones; se guardan jugadores, tablero y versión.
- **Postcondiciones:** La siguiente jugada cierra la ronda y aplica el nuevo reparto.
- **Resultado esperado:** Mismas instancias de ambos jugadores; tablero anterior intacto; siete fichas por jugador, ronda 2, turno 0 y versión incrementada una vez.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `590ad37f-7dc3-0f8e-3f40-a923ce339cc1`, duración `00:00:00.0010000`.

### PU-345. Mantener preparaciones independientes

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_FirstResultChanges_PreservesSecondResult`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L76).
- **Datos:** Sin parámetros; datos concretos descritos en Precondiciones.
- **Precondiciones:** Dos preparaciones concretas con IDs 1 y 2 y el mismo mazo completo.
- **Postcondiciones:** Se vacía una mano, extrae una ficha y abre tablero del primer resultado.
- **Resultado esperado:** Manos, orden y pozo del segundo permanecen idénticos; su tablero sigue vacío.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `1182079f-4bad-0f26-22ec-15dfbeae1361`, duración `00:00:00.0000001`.

### PU-346. Repartir a una cuenta y tres invitados

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_ThreeGuests_DealsSeparateHandsWithStableIds`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L41).
- **Datos:** Identificadores 1, -1, -2 y -3.
- **Precondiciones:** Mazo ordenado con 28 fichas.
- **Postcondiciones:** Se forman cuatro manos.
- **Resultado esperado:** Cada identificador aparece una vez con cinco fichas, independientemente del orden de apertura.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `c3812ed9-72b2-5f6b-d3e9-3acb98f57996`, duración `00:00:00.0050000`.

### PU-347. Rechazar identificador inválido sin cambiar entradas

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_InvalidPlayerId_RejectsWithoutChangingInputs(0)`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L14).
- **Datos:** Argumentos exactos de esta ejecución: `(0)`.
- **Precondiciones:** Lista de identificadores 1, 0 y mazo completo de 28 fichas. El segundo identificador es cero.
- **Postcondiciones:** No se obtiene preparación ni se altera la lista o el mazo.
- **Resultado esperado:** ArgumentException con ParamName playerIds; identificadores y mazo conservan contenido exacto.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `cc4e38e1-43d1-1c4b-b82b-fa4edbb5ad94`, duración `00:00:00.0000001`.

### PU-348. Rechazar identificador inválido sin cambiar entradas

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_InvalidPlayerId_RejectsWithoutChangingInputs(1)`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L14).
- **Datos:** Argumentos exactos de esta ejecución: `(1)`.
- **Precondiciones:** Lista de identificadores 1, 1 y mazo completo de 28 fichas. El identificador 1 está duplicado.
- **Postcondiciones:** No se obtiene preparación ni se altera la lista o el mazo.
- **Resultado esperado:** ArgumentException con ParamName playerIds; identificadores y mazo conservan contenido exacto.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ca31f183-b055-ad48-de98-83cac9e2b4fc`, duración `00:00:00.0000001`.

### PU-349. Separar preparación de identificadores de entrada

- **Clase:** `DominoAllFives.Server.Tests.RoundSetupTests`.
- **Caso ejecutable:** `Prepare_SourceIdsChange_PreservesPreparedPlayersAndBoard`.
- **Origen:** [RoundSetupTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RoundSetupTests.cs#L56).
- **Datos:** Sin parámetros; datos concretos descritos en Precondiciones.
- **Precondiciones:** IDs 1 y 2, mazo con 6-6 primero y 5-5 después; se obtiene PreparedRound.
- **Postcondiciones:** Se vacía la lista de IDs externa; permanece el resultado preparado.
- **Resultado esperado:** Dos jugadores en orden 1 y 2, mano inicial de siete, pozo de 14 y tablero sin fichas ni extremos.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `327f4657-dc28-44b8-e533-4bf04578efe9`, duración `00:00:00.0010000`.

### PU-350. Constructor_DefinedProfileIssue_PreservesIssue

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `Constructor_DefinedProfileIssue_PreservesIssue(InvalidProfilePicture)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L25).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Issue conserva exactamente el valor enumerado indicado.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `fed7f57f-02ca-8b61-a155-25e2ef679e72`, duración `00:00:00.0000001`.

### PU-351. Constructor_DefinedProfileIssue_PreservesIssue

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `Constructor_DefinedProfileIssue_PreservesIssue(InvalidProfilePictureFormat)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L25).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Issue conserva exactamente el valor enumerado indicado.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `bc8f3527-8061-22e9-9033-711c55cef5f4`, duración `00:00:00.0000001`.

### PU-352. Constructor_DefinedProfileIssue_PreservesIssue

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `Constructor_DefinedProfileIssue_PreservesIssue(InvalidUsername)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L25).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Issue conserva exactamente el valor enumerado indicado.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `75ddd399-2f49-f589-d3b2-9181cc21c4ef`, duración `00:00:00.0000001`.

### PU-353. Constructor_DefinedProfileIssue_PreservesIssue

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `Constructor_DefinedProfileIssue_PreservesIssue(PlayerNotFound)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L25).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Issue conserva exactamente el valor enumerado indicado.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `53fc85cc-e36d-f958-ec9f-848429f2dd8c`, duración `00:00:00.0010000`.

### PU-354. Constructor_DefinedProfileIssue_PreservesIssue

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `Constructor_DefinedProfileIssue_PreservesIssue(ProfilePictureTooLarge)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L25).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Issue conserva exactamente el valor enumerado indicado.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `2829392f-711e-5d21-e965-aa27f02e1375`, duración `00:00:00.0000001`.

### PU-355. Constructor_DefinedProfileIssue_PreservesIssue

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `Constructor_DefinedProfileIssue_PreservesIssue(SameUsername)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L25).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Issue conserva exactamente el valor enumerado indicado.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `0d7e3769-d630-aa16-6ede-df6cebd0c623`, duración `00:00:00.0000001`.

### PU-356. Constructor_DefinedProfileIssue_PreservesIssue

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `Constructor_DefinedProfileIssue_PreservesIssue(UsernameAlreadyExists)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L25).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Issue conserva exactamente el valor enumerado indicado.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `d9e851a8-4446-51b8-a236-ca68ce553a7a`, duración `00:00:00.0000001`.

### PU-357. Constructor_PictureControllerWithoutStorage_ThrowsArgumentNullException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `Constructor_PictureControllerWithoutStorage_ThrowsArgumentNullException`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L69).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentNullException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `6e69eee5-0eae-678e-eb54-bb91154b2822`, duración `00:00:00.0030000`.

### PU-358. Constructor_ProfileControllerWithoutStorage_ThrowsArgumentNullException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `Constructor_ProfileControllerWithoutStorage_ThrowsArgumentNullException`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L53).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentNullException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `2f6f5db5-dbfc-adf5-b1e5-471876a90eec`, duración `00:00:00.0010000`.

### PU-359. Constructor_UndefinedProfileIssue_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `Constructor_UndefinedProfileIssue_ThrowsArgumentOutOfRangeException(-1)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L37).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `1780a074-9a46-d3d9-1870-930fb42f197b`, duración `00:00:00.0010000`.

### PU-360. Constructor_UndefinedProfileIssue_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `Constructor_UndefinedProfileIssue_ThrowsArgumentOutOfRangeException(int.MaxValue)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L37).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `b8736f5d-28f3-726a-ed58-ce25e675df8e`, duración `00:00:00.0010000`.

### PU-361. GetProfile_InvalidPlayerId_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `GetProfile_InvalidPlayerId_ThrowsArgumentOutOfRangeException(-1)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L87).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `9406ee18-3da1-1979-d349-e3d6b8723b41`, duración `00:00:00.0010000`.

### PU-362. GetProfile_InvalidPlayerId_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `GetProfile_InvalidPlayerId_ThrowsArgumentOutOfRangeException(0)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L87).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `cefb64cd-1bef-8de3-c403-f2bbc12ae898`, duración `00:00:00.0120000`.

### PU-363. GetProfile_InvalidPlayerId_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `GetProfile_InvalidPlayerId_ThrowsArgumentOutOfRangeException(int.MinValue)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L87).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `9cec3fa8-8bc1-3fbb-5e7f-e1acaeb1f104`, duración `00:00:00.0010000`.

### PU-364. RemoveProfilePicture_InvalidPlayerId_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `RemoveProfilePicture_InvalidPlayerId_ThrowsArgumentOutOfRangeException(-1)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L195).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `0dbed0c4-2488-070a-4be6-7d723f9b1592`, duración `00:00:00.0020000`.

### PU-365. RemoveProfilePicture_InvalidPlayerId_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `RemoveProfilePicture_InvalidPlayerId_ThrowsArgumentOutOfRangeException(0)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L195).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `1a2334a6-7728-d2d5-048b-28356d0ce687`, duración `00:00:00.0020000`.

### PU-366. RemoveProfilePicture_InvalidPlayerId_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `RemoveProfilePicture_InvalidPlayerId_ThrowsArgumentOutOfRangeException(int.MinValue)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L195).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `3677addd-9d9b-2c6e-1fba-298a419f451d`, duración `00:00:00.0010000`.

### PU-367. SetProfilePicture_InvalidContent_ThrowsProfileRuleBeforePersistence

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `SetProfilePicture_InvalidContent_ThrowsProfileRuleBeforePersistence("absent",InvalidProfilePicture)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L217).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ProfileRuleException con Issue InvalidProfilePicture.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `bdc6c2ad-fe80-1bd8-0a19-263b5359d4e3`, duración `00:00:00.0040000`.

### PU-368. SetProfilePicture_InvalidContent_ThrowsProfileRuleBeforePersistence

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `SetProfilePicture_InvalidContent_ThrowsProfileRuleBeforePersistence("empty",InvalidProfilePicture)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L217).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ProfileRuleException con Issue InvalidProfilePicture.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `efeb92c3-0be2-248d-c0e4-0bf8861ad3ea`, duración `00:00:00.0020000`.

### PU-369. SetProfilePicture_InvalidContent_ThrowsProfileRuleBeforePersistence

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `SetProfilePicture_InvalidContent_ThrowsProfileRuleBeforePersistence("format-before-size",InvalidProfilePictureFormat)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L217).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ProfileRuleException con Issue InvalidProfilePictureFormat.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8fee0f79-6d2e-70fc-aef5-c744a0c07f0c`, duración `00:00:00.0020000`.

### PU-370. SetProfilePicture_InvalidContent_ThrowsProfileRuleBeforePersistence

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `SetProfilePicture_InvalidContent_ThrowsProfileRuleBeforePersistence("format",InvalidProfilePictureFormat)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L217).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ProfileRuleException con Issue InvalidProfilePictureFormat.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `78807926-6664-4bbe-5f11-84626d732fec`, duración `00:00:00.0020000`.

### PU-371. SetProfilePicture_InvalidContent_ThrowsProfileRuleBeforePersistence

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `SetProfilePicture_InvalidContent_ThrowsProfileRuleBeforePersistence("large",ProfilePictureTooLarge)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L217).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ProfileRuleException con Issue ProfilePictureTooLarge.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `310fc094-2383-47d9-7b49-fe22f9d1ee34`, duración `00:00:00.0060000`.

### PU-372. SetProfilePicture_InvalidContent_ThrowsProfileRuleBeforePersistence

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `SetProfilePicture_InvalidContent_ThrowsProfileRuleBeforePersistence("missing-name",InvalidProfilePictureFormat)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L217).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ProfileRuleException con Issue InvalidProfilePictureFormat.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `7f59f119-0e91-a43e-afdf-ea2c18b30738`, duración `00:00:00.0010000`.

### PU-373. SetProfilePicture_InvalidPlayerId_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `SetProfilePicture_InvalidPlayerId_ThrowsArgumentOutOfRangeException(-1)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L160).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `91a925b2-a937-bdb2-99a7-68ff90bd2be6`, duración `00:00:00.0010000`.

### PU-374. SetProfilePicture_InvalidPlayerId_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `SetProfilePicture_InvalidPlayerId_ThrowsArgumentOutOfRangeException(0)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L160).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `012757ef-508e-5a5a-f2b2-c1093d6329bf`, duración `00:00:00.0030000`.

### PU-375. SetProfilePicture_InvalidPlayerId_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `SetProfilePicture_InvalidPlayerId_ThrowsArgumentOutOfRangeException(int.MinValue)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L160).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `c5c201dc-41dd-e8f8-4d75-3216701ca8d0`, duración `00:00:00.0010000`.

### PU-376. SetProfilePicture_NullPicture_ThrowsArgumentNullExceptionBeforePersistence

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `SetProfilePicture_NullPicture_ThrowsArgumentNullExceptionBeforePersistence`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L177).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentNullException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `e4ebaede-d0ff-b3ef-52a2-ac940636527f`, duración `00:00:00.0030000`.

### PU-377. UpdateProfileName_InvalidPlayerId_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `UpdateProfileName_InvalidPlayerId_ThrowsArgumentOutOfRangeException(-1)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L105).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `07f87769-7b7b-168f-21d8-f366d32ecac4`, duración `00:00:00.0010000`.

### PU-378. UpdateProfileName_InvalidPlayerId_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `UpdateProfileName_InvalidPlayerId_ThrowsArgumentOutOfRangeException(0)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L105).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `4f921b5d-473d-22db-d939-fd8f04a956e9`, duración `00:00:00.0020000`.

### PU-379. UpdateProfileName_InvalidPlayerId_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `UpdateProfileName_InvalidPlayerId_ThrowsArgumentOutOfRangeException(int.MinValue)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L105).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `0cb58fb3-9c96-5c98-c957-111c5a3ac6cc`, duración `00:00:00.0010000`.

### PU-380. UpdateProfileWithPicture_NullReplacement_ThrowsArgumentNullExceptionBeforePersistence

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `UpdateProfileWithPicture_NullReplacement_ThrowsArgumentNullExceptionBeforePersistence`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L142).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentNullException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `1e4a963b-c96d-ccd9-57fe-67add28487ca`, duración `00:00:00.0010000`.

### PU-381. UpdateProfileWithPicture_InvalidPlayerId_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `UpdateProfileWithPicture_InvalidPlayerId_ThrowsArgumentOutOfRangeException(-1)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L122).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `2d269e61-64d1-bc86-5aca-a283b013ff51`, duración `00:00:00.0010000`.

### PU-382. UpdateProfileWithPicture_InvalidPlayerId_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.ProfileRuleTests`.
- **Caso ejecutable:** `UpdateProfileWithPicture_InvalidPlayerId_ThrowsArgumentOutOfRangeException(0)`.
- **Origen:** [ProfileRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ProfileRuleTests.cs#L122).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-06 y CU-07.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a84a40ec-4c4b-1866-ad6a-47395fd74b52`, duración `00:00:00.0020000`.

### PU-383. Constructor_DefinedRegistrationIssue_PreservesIssue

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Constructor_DefinedRegistrationIssue_PreservesIssue(EmailAlreadyExists)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L25).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Issue conserva exactamente el valor enumerado indicado.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `b98d9f48-c03d-011c-654f-990bce7ca5aa`, duración `00:00:00.0000001`.

### PU-384. Constructor_DefinedRegistrationIssue_PreservesIssue

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Constructor_DefinedRegistrationIssue_PreservesIssue(InvalidEmail)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L25).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Issue conserva exactamente el valor enumerado indicado.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `3c29af03-33c1-8c8c-549d-f30704dc1346`, duración `00:00:00.0000001`.

### PU-385. Constructor_DefinedRegistrationIssue_PreservesIssue

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Constructor_DefinedRegistrationIssue_PreservesIssue(InvalidPassword)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L25).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Issue conserva exactamente el valor enumerado indicado.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `9eef0367-6450-7c81-fada-c5098816bd8e`, duración `00:00:00.0000001`.

### PU-386. Constructor_DefinedRegistrationIssue_PreservesIssue

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Constructor_DefinedRegistrationIssue_PreservesIssue(InvalidRegistrationData)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L25).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Issue conserva exactamente el valor enumerado indicado.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `0f64d45a-1e30-6912-c741-69be6b65683e`, duración `00:00:00.0010000`.

### PU-387. Constructor_DefinedRegistrationIssue_PreservesIssue

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Constructor_DefinedRegistrationIssue_PreservesIssue(InvalidUsername)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L25).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Issue conserva exactamente el valor enumerado indicado.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `6193de3c-91ff-959e-01a3-e575959642a8`, duración `00:00:00.0000001`.

### PU-388. Constructor_DefinedRegistrationIssue_PreservesIssue

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Constructor_DefinedRegistrationIssue_PreservesIssue(UsernameAlreadyExists)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L25).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Issue conserva exactamente el valor enumerado indicado.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `b9e0e054-3be1-1e89-7746-447e2c6b2801`, duración `00:00:00.0000001`.

### PU-389. Constructor_UndefinedRegistrationIssue_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Constructor_UndefinedRegistrationIssue_ThrowsArgumentOutOfRangeException(-1)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L37).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `fe705529-b617-0f1e-830a-805d41d631e9`, duración `00:00:00.0020000`.

### PU-390. Constructor_UndefinedRegistrationIssue_ThrowsArgumentOutOfRangeException

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Constructor_UndefinedRegistrationIssue_ThrowsArgumentOutOfRangeException(int.MaxValue)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L37).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentOutOfRangeException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `d8f83a87-317d-b6d9-7ce6-c76daf8996bc`, duración `00:00:00.0010000`.

### PU-391. Register_InvalidFields_ThrowsRegistrationRuleBeforePersistence

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Register_InvalidFields_ThrowsRegistrationRuleBeforePersistence("   ","invalid-email","weak",InvalidUsername)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L127).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza RegistrationRuleException con Issue InvalidUsername.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `11f19d2f-eb15-d1be-c1c2-b5887c7a1cbf`, duración `00:00:00.0030000`.

### PU-392. Register_InvalidFields_ThrowsRegistrationRuleBeforePersistence

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Register_InvalidFields_ThrowsRegistrationRuleBeforePersistence("player","invalid-email","weak",InvalidEmail)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L127).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza RegistrationRuleException con Issue InvalidEmail.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `6e639232-4bdb-8046-e510-cc6e6d43f510`, duración `00:00:00.0010000`.

### PU-393. Register_InvalidFields_ThrowsRegistrationRuleBeforePersistence

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Register_InvalidFields_ThrowsRegistrationRuleBeforePersistence("player","player@gmail.com","weak",InvalidPassword)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L127).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza RegistrationRuleException con Issue InvalidPassword.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `7d96cdbd-06b2-b2a7-bacc-336c519c903e`, duración `00:00:00.0050000`.

### PU-394. Register_NullRegistration_ThrowsArgumentNullExceptionBeforePersistence

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Register_NullRegistration_ThrowsArgumentNullExceptionBeforePersistence`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L153).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentNullException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `6a0dd70d-c09e-85b8-050d-67aca13ffa1f`, duración `00:00:00.0020000`.

### PU-395. Validate_InvalidFields_ThrowsOrderedRegistrationRule

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Validate_InvalidFields_ThrowsOrderedRegistrationRule("   ","invalid-email","weak",InvalidUsername)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L100).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza RegistrationRuleException con Issue InvalidUsername.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `2afd6443-31aa-ac22-b036-f505de4df095`, duración `00:00:00.0010000`.

### PU-396. Validate_InvalidFields_ThrowsOrderedRegistrationRule

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Validate_InvalidFields_ThrowsOrderedRegistrationRule("player","invalid-email","weak",InvalidEmail)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L100).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza RegistrationRuleException con Issue InvalidEmail.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `2e7feaf9-d0b5-889c-ae8d-cbe24ffcecd9`, duración `00:00:00.0010000`.

### PU-397. Validate_InvalidFields_ThrowsOrderedRegistrationRule

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Validate_InvalidFields_ThrowsOrderedRegistrationRule("player","player@example.com","StrongPass1!",InvalidEmail)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L100).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza RegistrationRuleException con Issue InvalidEmail.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `cf62c2a2-df41-96e5-c24e-b461ea967cb7`, duración `00:00:00.0000001`.

### PU-398. Validate_InvalidFields_ThrowsOrderedRegistrationRule

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Validate_InvalidFields_ThrowsOrderedRegistrationRule("player","player@gmail.com","weak",InvalidPassword)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L100).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza RegistrationRuleException con Issue InvalidPassword.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `b3f2d5e7-8571-677c-e2c2-a54b0efcdf1f`, duración `00:00:00.0010000`.

### PU-399. Validate_InvalidFields_ThrowsOrderedRegistrationRule

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Validate_InvalidFields_ThrowsOrderedRegistrationRule("player","player@gmail.com",null,InvalidPassword)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L100).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza RegistrationRuleException con Issue InvalidPassword.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `0a074c6a-7039-21e0-43f0-f2d4f1bfebe4`, duración `00:00:00.0010000`.

### PU-400. Validate_InvalidFields_ThrowsOrderedRegistrationRule

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Validate_InvalidFields_ThrowsOrderedRegistrationRule("player",null,"StrongPass1!",InvalidEmail)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L100).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza RegistrationRuleException con Issue InvalidEmail.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8f61d318-6266-7b83-0f1f-2ec9f7ab49d6`, duración `00:00:00.0000001`.

### PU-401. Validate_InvalidFields_ThrowsOrderedRegistrationRule

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Validate_InvalidFields_ThrowsOrderedRegistrationRule(null,"player@gmail.com","StrongPass1!",InvalidUsername)`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L100).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza RegistrationRuleException con Issue InvalidUsername.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8c41192c-8ec5-abd0-f2d8-102750eba063`, duración `00:00:00.0010000`.

### PU-402. Validate_NullRegistration_ThrowsArgumentNullException

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Validate_NullRegistration_ThrowsArgumentNullException`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L74).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** Se lanza ArgumentNullException.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `5864d796-3dbb-f460-35c8-4d952f911b71`, duración `00:00:00.0010000`.

### PU-403. Validate_ValidRegistration_DoesNotThrow

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Validate_ValidRegistration_DoesNotThrow`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L54).
- **Datos:** Parámetros concretos incluidos en el nombre del caso; tipos reales del servidor.
- **Precondiciones:** Componentes concretos y datos controlados; no se requiere infraestructura externa.
- **Resultado esperado:** La validación termina sin excepción.
- **Postcondiciones:** Se satisface la aserción sin abrir persistencia ni modificar entradas.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `58563856-aa9e-8a3c-8bcb-f942f0c8e609`, duración `00:00:00.0010000`.

### PU-404. Evaluar acceso por estado de cuenta

- **Clase:** `DominoAllFives.Server.Tests.AccountAccessStatusTests`.
- **Caso ejecutable:** `EnsureCanLogin_StoredFlags_ReturnsExpectedStatus(True,False,InvalidCredentials)`.
- **Origen:** [AccountAccessStatusTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/AccountAccessStatusTests.cs#L14).
- **Datos:** `(True,False,InvalidCredentials)`
- **Precondiciones:** Cuenta con IsDeleted=True e IsBanned=False.
- **Postcondiciones:** Se calcula el estado de acceso.
- **Resultado esperado:** LoginStatus.InvalidCredentials.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f03d75a8-2a8a-d438-91fa-f462050f2937`, duración `00:00:00.0000001`.

### PU-405. Cancelar el aviso de error

- **Clase:** `DominoAllFives.Client.Tests.BackgroundJobTests`.
- **Caso ejecutable:** `Complete_CancelledFailure_SuppressesFailureCallback`.
- **Origen:** [BackgroundJobTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/BackgroundJobTests.cs#L65).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Trabajo fallido y cancelado.
- **Postcondiciones:** Se conserva NotSupportedException.
- **Resultado esperado:** No se invoca el callback de error.
- **Referencia funcional:** Cliente transversal.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `2fddba45-0e47-2e2f-2152-8fa00608776c`, duración `00:00:00.0080000`.

### PU-406. Propagar el error del trabajo

- **Clase:** `DominoAllFives.Client.Tests.BackgroundJobTests`.
- **Caso ejecutable:** `Execute_WorkFails_DeliversOriginalExceptionToFailureCallback`.
- **Origen:** [BackgroundJobTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/BackgroundJobTests.cs#L11).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** La operación lanza una excepción conocida.
- **Postcondiciones:** El trabajo conserva el error.
- **Resultado esperado:** El callback recibe la misma instancia.
- **Referencia funcional:** Cliente transversal.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `ccfac087-e3f4-0dfa-39aa-42d964af3fb3`, duración `00:00:00.0010000`.

### PU-407. Entregar el resultado del trabajo

- **Clase:** `DominoAllFives.Client.Tests.BackgroundJobTests`.
- **Caso ejecutable:** `Execute_WorkSucceeds_DeliversResultAndState`.
- **Origen:** [BackgroundJobTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/BackgroundJobTests.cs#L39).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** La operación devuelve true con un estado de referencia.
- **Postcondiciones:** El trabajo termina sin error.
- **Resultado esperado:** El callback recibe true y el mismo estado.
- **Referencia funcional:** Cliente transversal.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `5ba7dd11-51d3-9817-4981-463236924945`, duración `00:00:00.0010000`.

### PU-408. Distribuir las fichas en cuatro extremos

- **Clase:** `DominoAllFives.Client.Tests.BoardLayoutTests`.
- **Caso ejecutable:** `Arrange_FourEnds_PreservesAllTilesAcrossMixedLayouts`.
- **Origen:** [BoardLayoutTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/BoardLayoutTests.cs#L51).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Tablero de 28 fichas con orientaciones mixtas.
- **Postcondiciones:** Se calculan las posiciones.
- **Resultado esperado:** Las 28 fichas quedan sin traslapes.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `0fc12b21-6f4a-5a63-9f6e-cbb9dc028204`, duración `00:00:00.0290000`.

### PU-409. Doblar una rama larga del tablero

- **Clase:** `DominoAllFives.Client.Tests.BoardLayoutTests`.
- **Caso ejecutable:** `Arrange_LongEnd_BendsWithoutOverlaps(Bottom)`.
- **Origen:** [BoardLayoutTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/BoardLayoutTests.cs#L18).
- **Datos:** `(Bottom)`
- **Precondiciones:** 28 fichas en la dirección Bottom.
- **Postcondiciones:** Se calcula la trayectoria.
- **Resultado esperado:** 28 posiciones sin traslapes ni coordenadas negativas.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `e6c9b0db-7935-4dfa-d023-8726dacde7f6`, duración `00:00:00.0000001`.

### PU-410. Doblar una rama larga del tablero

- **Clase:** `DominoAllFives.Client.Tests.BoardLayoutTests`.
- **Caso ejecutable:** `Arrange_LongEnd_BendsWithoutOverlaps(Left)`.
- **Origen:** [BoardLayoutTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/BoardLayoutTests.cs#L18).
- **Datos:** `(Left)`
- **Precondiciones:** 28 fichas en la dirección Left.
- **Postcondiciones:** Se calcula la trayectoria.
- **Resultado esperado:** 28 posiciones sin traslapes ni coordenadas negativas.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `dfc2997b-d07e-a101-45f1-b5422ffca684`, duración `00:00:00.0020000`.

### PU-411. Doblar una rama larga del tablero

- **Clase:** `DominoAllFives.Client.Tests.BoardLayoutTests`.
- **Caso ejecutable:** `Arrange_LongEnd_BendsWithoutOverlaps(Right)`.
- **Origen:** [BoardLayoutTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/BoardLayoutTests.cs#L18).
- **Datos:** `(Right)`
- **Precondiciones:** 28 fichas en la dirección Right.
- **Postcondiciones:** Se calcula la trayectoria.
- **Resultado esperado:** 28 posiciones sin traslapes ni coordenadas negativas.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `c7b365e7-1ec1-d938-d5a5-63cd57e2398d`, duración `00:00:00.0000001`.

### PU-412. Doblar una rama larga del tablero

- **Clase:** `DominoAllFives.Client.Tests.BoardLayoutTests`.
- **Caso ejecutable:** `Arrange_LongEnd_BendsWithoutOverlaps(Top)`.
- **Origen:** [BoardLayoutTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/BoardLayoutTests.cs#L18).
- **Datos:** `(Top)`
- **Precondiciones:** 28 fichas en la dirección Top.
- **Postcondiciones:** Se calcula la trayectoria.
- **Resultado esperado:** 28 posiciones sin traslapes ni coordenadas negativas.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `7e8bbe00-45e7-6323-765d-e736bca79752`, duración `00:00:00.0000001`.

### PU-413. Comprobar la restricción actual del chat para invitados

- **Clase:** `DominoAllFives.Server.Tests.ChatControllerTests`.
- **Caso ejecutable:** `SendMessage_Guest_RejectsBeforeLookingUpRecipients(Lobby)`.
- **Origen:** [ChatControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ChatControllerTests.cs#L15).
- **Datos:** `(Lobby)`
- **Precondiciones:** GUEST con identificador 1 y mensaje Hola en Lobby.
- **Postcondiciones:** Se rechaza el envío.
- **Resultado esperado:** UnauthorizedAccessException.
- **Referencia funcional:** CU-22.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `c7ad2ec8-fdef-15bf-b037-c07bebceaf77`, duración `00:00:00.0050000`.

### PU-414. Comprobar la restricción actual del chat para invitados

- **Clase:** `DominoAllFives.Server.Tests.ChatControllerTests`.
- **Caso ejecutable:** `SendMessage_Guest_RejectsBeforeLookingUpRecipients(Match)`.
- **Origen:** [ChatControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ChatControllerTests.cs#L15).
- **Datos:** `(Match)`
- **Precondiciones:** GUEST con identificador 1 y mensaje Hola en Match.
- **Postcondiciones:** Se rechaza el envío.
- **Resultado esperado:** UnauthorizedAccessException.
- **Referencia funcional:** CU-22.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `78c950ac-d6c1-d550-8000-0fd0c75d6043`, duración `00:00:00.0010000`.

### PU-415. Rechazar un destino de chat inválido

- **Clase:** `DominoAllFives.Server.Tests.ChatControllerTests`.
- **Caso ejecutable:** `SendMessage_InvalidDestination_RejectsMessage(-1,Match)`.
- **Origen:** [ChatControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ChatControllerTests.cs#L32).
- **Datos:** `(-1,Match)`
- **Precondiciones:** Player1 envía Hola con ContextId=-1 y Scope=Match.
- **Postcondiciones:** Se rechaza el envío.
- **Resultado esperado:** ArgumentOutOfRangeException para message.
- **Referencia funcional:** CU-22.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f6fc0067-bf37-6e10-5c14-6555ae87cf08`, duración `00:00:00.0000001`.

### PU-416. Rechazar un destino de chat inválido

- **Clase:** `DominoAllFives.Server.Tests.ChatControllerTests`.
- **Caso ejecutable:** `SendMessage_InvalidDestination_RejectsMessage(0,Lobby)`.
- **Origen:** [ChatControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ChatControllerTests.cs#L32).
- **Datos:** `(0,Lobby)`
- **Precondiciones:** Player1 envía Hola con ContextId=0 y Scope=Lobby.
- **Postcondiciones:** Se rechaza el envío.
- **Resultado esperado:** ArgumentOutOfRangeException para message.
- **Referencia funcional:** CU-22.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8d1f2442-f788-757c-82e9-7f697fe76d38`, duración `00:00:00.0010000`.

### PU-417. Rechazar un destino de chat inválido

- **Clase:** `DominoAllFives.Server.Tests.ChatControllerTests`.
- **Caso ejecutable:** `SendMessage_InvalidDestination_RejectsMessage(1,999)`.
- **Origen:** [ChatControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/ChatControllerTests.cs#L32).
- **Datos:** `(1,999)`
- **Precondiciones:** Player1 envía Hola con ContextId=1 y Scope=999.
- **Postcondiciones:** Se rechaza el envío.
- **Resultado esperado:** ArgumentOutOfRangeException para message.
- **Referencia funcional:** CU-22.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8fdc4c37-004e-f76f-5bb1-5e839af8ab3d`, duración `00:00:00.0010000`.

### PU-418. Conservar los datos de acceso

- **Clase:** `DominoAllFives.Client.Tests.CredentialsTests`.
- **Caso ejecutable:** `Serialize_Credentials_PreservesWireNameAndPassword`.
- **Origen:** [CredentialsTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/CredentialsTests.cs#L13).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Usuario player y contraseña con dos espacios a cada lado.
- **Postcondiciones:** Se reconstruyen las credenciales en memoria.
- **Resultado esperado:** Se conserva el contrato Credentials, el usuario y la contraseña con sus espacios.
- **Referencia funcional:** Acceso y cuenta.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `e5b0a17a-940e-fc41-46ea-2d0a033b672c`, duración `00:00:00.0060000`.

### PU-419. Sustituir un código de verificación

- **Clase:** `DominoAllFives.Server.Tests.EmailVerificationTests`.
- **Caso ejecutable:** `Activate_ReplacesPreviousChallengeAndRestartsLifetime`.
- **Origen:** [EmailVerificationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/EmailVerificationTests.cs#L131).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Se emite un reemplazo al vencer el código anterior.
- **Postcondiciones:** La vigencia vuelve a ser de dos minutos.
- **Resultado esperado:** El contexto anterior da VerificationRequired y los dígitos anteriores dan VerificationIncorrect.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `344f5d3c-961e-b27f-524e-872b21ae40c1`, duración `00:00:00.0070000`.

### PU-420. Evaluar el límite de reenvío

- **Clase:** `DominoAllFives.Server.Tests.EmailVerificationTests`.
- **Caso ejecutable:** `CanSend_AtResendBoundary_EnforcesCooldown(-1,False)`.
- **Origen:** [EmailVerificationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/EmailVerificationTests.cs#L99).
- **Datos:** `(-1,False)`
- **Precondiciones:** Instante igual a ResendAfter desplazado -1 ticks.
- **Postcondiciones:** Se evalúa el permiso de envío.
- **Resultado esperado:** CanSend devuelve False.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `1595dd54-c830-e590-859a-b81aa54c879d`, duración `00:00:00.0010000`.

### PU-421. Evaluar el límite de reenvío

- **Clase:** `DominoAllFives.Server.Tests.EmailVerificationTests`.
- **Caso ejecutable:** `CanSend_AtResendBoundary_EnforcesCooldown(0,True)`.
- **Origen:** [EmailVerificationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/EmailVerificationTests.cs#L99).
- **Datos:** `(0,True)`
- **Precondiciones:** Instante igual a ResendAfter desplazado 0 ticks.
- **Postcondiciones:** Se evalúa el permiso de envío.
- **Resultado esperado:** CanSend devuelve True.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `0786cece-1486-16b0-e1bc-f3b49e4e637c`, duración `00:00:00.0000001`.

### PU-422. Evaluar el límite de reenvío

- **Clase:** `DominoAllFives.Server.Tests.EmailVerificationTests`.
- **Caso ejecutable:** `CanSend_AtResendBoundary_EnforcesCooldown(1,True)`.
- **Origen:** [EmailVerificationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/EmailVerificationTests.cs#L99).
- **Datos:** `(1,True)`
- **Precondiciones:** Instante igual a ResendAfter desplazado 1 ticks.
- **Postcondiciones:** Se evalúa el permiso de envío.
- **Resultado esperado:** CanSend devuelve True.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `b573785b-17f8-96db-44a4-0bcfdd92cd35`, duración `00:00:00.0000001`.

### PU-423. Validar el código vigente

- **Clase:** `DominoAllFives.Server.Tests.EmailVerificationTests`.
- **Caso ejecutable:** `CheckCode_CorrectCode_AcceptsVerification`.
- **Origen:** [EmailVerificationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/EmailVerificationTests.cs#L58).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Código original y clave de verificación correspondiente.
- **Postcondiciones:** La comprobación concluye sin incidencia.
- **Resultado esperado:** CheckCode devuelve null.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `57f4b84b-dcdf-85ad-1241-865b222358ce`, duración `00:00:00.0010000`.

### PU-424. Registrar un código incorrecto

- **Clase:** `DominoAllFives.Server.Tests.EmailVerificationTests`.
- **Caso ejecutable:** `CheckCode_WrongCode_RecordsAttempt(0,VerificationIncorrect)`.
- **Origen:** [EmailVerificationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/EmailVerificationTests.cs#L66).
- **Datos:** `(0,VerificationIncorrect)`
- **Precondiciones:** El código difiere del emitido y hay 0 intentos previos.
- **Postcondiciones:** El contador queda en 1.
- **Resultado esperado:** VerificationIncorrect.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `e685a51e-158c-2cfd-733e-cc0e85d52562`, duración `00:00:00.0010000`.

### PU-425. Registrar un código incorrecto

- **Clase:** `DominoAllFives.Server.Tests.EmailVerificationTests`.
- **Caso ejecutable:** `CheckCode_WrongCode_RecordsAttempt(1,VerificationIncorrect)`.
- **Origen:** [EmailVerificationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/EmailVerificationTests.cs#L66).
- **Datos:** `(1,VerificationIncorrect)`
- **Precondiciones:** El código difiere del emitido y hay 1 intentos previos.
- **Postcondiciones:** El contador queda en 2.
- **Resultado esperado:** VerificationIncorrect.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a21e0bf4-c8a5-3662-44bb-a1b757fa9ff0`, duración `00:00:00.0000001`.

### PU-426. Registrar un código incorrecto

- **Clase:** `DominoAllFives.Server.Tests.EmailVerificationTests`.
- **Caso ejecutable:** `CheckCode_WrongCode_RecordsAttempt(2,VerificationAttemptsExhausted)`.
- **Origen:** [EmailVerificationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/EmailVerificationTests.cs#L66).
- **Datos:** `(2,VerificationAttemptsExhausted)`
- **Precondiciones:** El código difiere del emitido y hay 2 intentos previos.
- **Postcondiciones:** El contador queda en 3.
- **Resultado esperado:** VerificationAttemptsExhausted.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `3a048df5-75a8-7abb-66d1-52e4815c5047`, duración `00:00:00.0000001`.

### PU-427. Evaluar la caducidad del código

- **Clase:** `DominoAllFives.Server.Tests.EmailVerificationTests`.
- **Caso ejecutable:** `CheckState_AtExpirationBoundary_EnforcesValidity(-1,null)`.
- **Origen:** [EmailVerificationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/EmailVerificationTests.cs#L89).
- **Datos:** `(-1,null)`
- **Precondiciones:** Instante igual a ExpiresAt desplazado -1 ticks.
- **Postcondiciones:** Se determina la vigencia del código.
- **Resultado esperado:** CheckState devuelve null.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `7af3e2b7-7cdf-3a00-e79f-d905316f2d3b`, duración `00:00:00.0010000`.

### PU-428. Evaluar la caducidad del código

- **Clase:** `DominoAllFives.Server.Tests.EmailVerificationTests`.
- **Caso ejecutable:** `CheckState_AtExpirationBoundary_EnforcesValidity(0,VerificationExpired)`.
- **Origen:** [EmailVerificationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/EmailVerificationTests.cs#L89).
- **Datos:** `(0,VerificationExpired)`
- **Precondiciones:** Instante igual a ExpiresAt desplazado 0 ticks.
- **Postcondiciones:** Se determina la vigencia del código.
- **Resultado esperado:** CheckState devuelve VerificationExpired.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a5e466ec-1cb0-1ce1-6d57-9eb1629a0cea`, duración `00:00:00.0000001`.

### PU-429. Evaluar la caducidad del código

- **Clase:** `DominoAllFives.Server.Tests.EmailVerificationTests`.
- **Caso ejecutable:** `CheckState_AtExpirationBoundary_EnforcesValidity(1,VerificationExpired)`.
- **Origen:** [EmailVerificationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/EmailVerificationTests.cs#L89).
- **Datos:** `(1,VerificationExpired)`
- **Precondiciones:** Instante igual a ExpiresAt desplazado 1 ticks.
- **Postcondiciones:** Se determina la vigencia del código.
- **Resultado esperado:** CheckState devuelve VerificationExpired.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `5b3e43bc-83f6-5303-ce47-29606c383c95`, duración `00:00:00.0000001`.

### PU-430. Descartar una verificación ajena

- **Clase:** `DominoAllFives.Server.Tests.EmailVerificationTests`.
- **Caso ejecutable:** `CheckState_ChallengeBelongsToAnotherAttempt_RejectsVerification("context")`.
- **Origen:** [EmailVerificationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/EmailVerificationTests.cs#L109).
- **Datos:** `("context")`
- **Precondiciones:** Se modifica el campo "context" de la solicitud.
- **Postcondiciones:** Se rechaza la verificación.
- **Resultado esperado:** VerificationRequired.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `36babd5a-0b0d-f344-c57c-642be5317372`, duración `00:00:00.0000001`.

### PU-431. Descartar una verificación ajena

- **Clase:** `DominoAllFives.Server.Tests.EmailVerificationTests`.
- **Caso ejecutable:** `CheckState_ChallengeBelongsToAnotherAttempt_RejectsVerification("email")`.
- **Origen:** [EmailVerificationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/EmailVerificationTests.cs#L109).
- **Datos:** `("email")`
- **Precondiciones:** Se modifica el campo "email" de la solicitud.
- **Postcondiciones:** Se rechaza la verificación.
- **Resultado esperado:** VerificationRequired.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ee4b01b6-da75-0e0c-06a3-eafb15b079bc`, duración `00:00:00.0010000`.

### PU-432. Descartar una verificación ajena

- **Clase:** `DominoAllFives.Server.Tests.EmailVerificationTests`.
- **Caso ejecutable:** `CheckState_ChallengeBelongsToAnotherAttempt_RejectsVerification("purpose")`.
- **Origen:** [EmailVerificationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/EmailVerificationTests.cs#L109).
- **Datos:** `("purpose")`
- **Precondiciones:** Se modifica el campo "purpose" de la solicitud.
- **Postcondiciones:** Se rechaza la verificación.
- **Resultado esperado:** VerificationRequired.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `8b4603b0-4d01-c5d1-c2aa-5ce346d34b95`, duración `00:00:00.0000001`.

### PU-433. Impedir intentos adicionales

- **Clase:** `DominoAllFives.Server.Tests.EmailVerificationTests`.
- **Caso ejecutable:** `CheckState_ExhaustedChallenge_RejectsFurtherVerification`.
- **Origen:** [EmailVerificationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/EmailVerificationTests.cs#L78).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** El código acumula tres intentos.
- **Postcondiciones:** Se deniega la comprobación.
- **Resultado esperado:** VerificationAttemptsExhausted.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `73835f81-e7a3-f1f1-7343-9dfda913c74b`, duración `00:00:00.0000001`.

### PU-434. Rechazar un código consumido

- **Clase:** `DominoAllFives.Server.Tests.EmailVerificationTests`.
- **Caso ejecutable:** `CheckState_UsedCode_RejectsVerification`.
- **Origen:** [EmailVerificationTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/EmailVerificationTests.cs#L123).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Código marcado como usado.
- **Postcondiciones:** Se deniega la reutilización.
- **Resultado esperado:** VerificationUnavailable.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `ff3d1f91-2aee-b3f0-4365-2b74f6921c54`, duración `00:00:00.0000001`.

### PU-435. Denegar el envío tras salir de la sala

- **Clase:** `DominoAllFives.Server.Tests.LobbyManagerTests`.
- **Caso ejecutable:** `GetChatRecipientIds_FormerMember_RejectsSender`.
- **Origen:** [LobbyManagerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyManagerTests.cs#L264).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** El jugador 2 abandona la sala del jugador 1.
- **Postcondiciones:** Se rechaza la consulta de destinatarios de 2.
- **Resultado esperado:** ChatRuleException con PlayerNotInChat.
- **Referencia funcional:** CU-22.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `e2d874bd-e6ee-e9a2-a7fc-61e4863fb353`, duración `00:00:00.0010000`.

### PU-436. Excluir del chat a quien abandonó la sala

- **Clase:** `DominoAllFives.Server.Tests.LobbyManagerTests`.
- **Caso ejecutable:** `GetChatRecipientIds_PlayerLeft_ReturnsOnlyCurrentMembers`.
- **Origen:** [LobbyManagerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyManagerTests.cs#L247).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Entran 1, 2 y 3. Sale 2 y envía 3.
- **Postcondiciones:** Se obtiene la lista de destinatarios actuales.
- **Resultado esperado:** Solo figuran 1 y 3, incluido el remitente.
- **Referencia funcional:** CU-22.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `b1ef2df2-78b2-5313-97fa-dbee5ee5e6e0`, duración `00:00:00.0020000`.

### PU-437. Rechazar expulsiones inválidas

- **Clase:** `DominoAllFives.Server.Tests.LobbyManagerTests`.
- **Caso ejecutable:** `KickPlayer_InvalidRequests_DoNotPersist`.
- **Origen:** [LobbyManagerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyManagerTests.cs#L174).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Sala de dos jugadores. Se prueban falta de autoridad, autoexpulsión y miembro ausente.
- **Postcondiciones:** No se llama al delegado de persistencia.
- **Resultado esperado:** UnauthorizedAccessException, SelfExpulsionNotAllowed y PlayerNotInLobby respectivamente.
- **Referencia funcional:** CU-19.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `04d82c9b-e6b1-9bd3-85a6-c1d98c1f5ba9`, duración `00:00:00.0010000`.

### PU-438. Conservar la sala si falla la expulsión

- **Clase:** `DominoAllFives.Server.Tests.LobbyManagerTests`.
- **Caso ejecutable:** `KickPlayer_PersistenceFails_RetainsMembershipAndAllowsStart`.
- **Origen:** [LobbyManagerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyManagerTests.cs#L193).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** El delegado de guardado lanza InvalidOperationException.
- **Postcondiciones:** Se puede preparar la partida con ambos jugadores y sin expulsados.
- **Resultado esperado:** Se propaga la excepción sin publicar y al preparar se rechaza otra expulsión con Unavailable.
- **Referencia funcional:** CU-19.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `0cd88bbf-dfd8-a7be-4ade-8b4af141a833`, duración `00:00:00.0010000`.

### PU-439. Comprobar el contrato del aviso de turno

- **Clase:** `DominoAllFives.Server.Tests.MatchContractTests`.
- **Caso ejecutable:** `DataContract_Model_DeclaresSimpleMembers(DominoAllFives.Contracts.Gameplay.TurnActionNotice)`.
- **Origen:** [MatchContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchContractTests.cs#L27).
- **Datos:** `(DominoAllFives.Contracts.Gameplay.TurnActionNotice)`
- **Precondiciones:** Tipo TurnActionNotice disponible para reflexión.
- **Postcondiciones:** Se inspeccionan sus propiedades.
- **Resultado esperado:** DataContract y miembros DataMember opcionales con Order igual a -1.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a381cb22-f580-4849-2865-483126eafe3d`, duración `00:00:00.0000001`.

### PU-440. Reconstruir un historial vacío

- **Clase:** `DominoAllFives.Server.Tests.MatchHistoryContractTests`.
- **Caso ejecutable:** `Serialize_EmptyHistory_ReturnsEmptyCollection`.
- **Origen:** [MatchHistoryContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchHistoryContractTests.cs#L13).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Historial sin partidas.
- **Postcondiciones:** Se deserializa el contenido en memoria.
- **Resultado esperado:** Matches es una colección vacía.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `5910bd5a-2876-bbac-5476-a853c2db760f`, duración `00:00:00.0070000`.

### PU-441. Conservar una victoria de invitado

- **Clase:** `DominoAllFives.Server.Tests.MatchHistoryContractTests`.
- **Caso ejecutable:** `Serialize_GuestVictory_PreservesAccountScoreAndActualPosition`.
- **Origen:** [MatchHistoryContractTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchHistoryContractTests.cs#L24).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Partida 35 del 29/12/2026 a las 18:30 UTC con GuestWon activo.
- **Postcondiciones:** Se recupera una sola cuenta.
- **Resultado esperado:** Se conservan identificador, fecha, victoria invitada y Player con 150 puntos en segundo lugar.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `5fe0c800-9aeb-ea3e-b18e-927515c3d05d`, duración `00:00:00.0110000`.

### PU-442. Proyectar una cuenta eliminada

- **Clase:** `DominoAllFives.Server.Tests.MatchHistoryControllerTests`.
- **Caso ejecutable:** `CreateRecord_DeletedAccount_PreservesCurrentUsernameAndFinalScore`.
- **Origen:** [MatchHistoryControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchHistoryControllerTests.cs#L154).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Partida 35 con GuestWon activo y cuenta eliminada Current.
- **Postcondiciones:** Se forma el registro de historial.
- **Resultado esperado:** Se conservan 35, GuestWon, Current, 150 puntos y segundo lugar.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `1db5b831-d4af-6e00-f3fc-d4c11dee9415`, duración `00:00:00.0040000`.

### PU-443. Conservar puntos sobre la meta

- **Clase:** `DominoAllFives.Server.Tests.MatchHistoryControllerTests`.
- **Caso ejecutable:** `GetParticipants_AboveTarget_PreservesFullScore`.
- **Origen:** [MatchHistoryControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchHistoryControllerTests.cs#L40).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Cuentas 1 y 2 con 205 y 180 puntos.
- **Postcondiciones:** Se selecciona el primer lugar.
- **Resultado esperado:** El puntaje ganador sigue siendo 205.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `4d1b6e4b-efda-60f2-8f1a-0322fd4b1239`, duración `00:00:00.0020000`.

### PU-444. Calcular posiciones con victoria invitada

- **Clase:** `DominoAllFives.Server.Tests.MatchHistoryControllerTests`.
- **Caso ejecutable:** `GetParticipants_MixedMatch_PreservesTiesAndExcludesGuestWinner`.
- **Origen:** [MatchHistoryControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchHistoryControllerTests.cs#L16).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** El invitado 4 suma 205 y las cuentas 1, 2 y 3 suman 150, 150 y 90.
- **Postcondiciones:** Solo se proyectan las tres cuentas con su puntaje.
- **Resultado esperado:** Posiciones 2, 2 y 4 respectivamente.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `f845ad5d-4732-2c9f-73fb-ec0a89990057`, duración `00:00:00.0010000`.

### PU-445. Rechazar participantes duplicados

- **Clase:** `DominoAllFives.Server.Tests.MatchHistoryControllerTests`.
- **Caso ejecutable:** `HasValidWinner_DuplicatePlayer_RejectsResult`.
- **Origen:** [MatchHistoryControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchHistoryControllerTests.cs#L110).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Partida completada con el jugador 1 dos veces, con 205 y 10 puntos.
- **Postcondiciones:** El resultado queda invalidado.
- **Resultado esperado:** HasValidWinner devuelve false.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `d134fb97-eae7-c223-f6f2-d674799ebc47`, duración `00:00:00.0010000`.

### PU-446. Validar la fase y el ganador declarado

- **Clase:** `DominoAllFives.Server.Tests.MatchHistoryControllerTests`.
- **Caso ejecutable:** `HasValidWinner_FinalScores_RequiresOneWinningParticipant(Cancelled,1,False)`.
- **Origen:** [MatchHistoryControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchHistoryControllerTests.cs#L61).
- **Datos:** `(Cancelled,1,False)`
- **Precondiciones:** Fase Cancelled, puntos 205 y 100. Ganador declarado 1.
- **Postcondiciones:** Se determina la validez del resultado.
- **Resultado esperado:** HasValidWinner devuelve False.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `92a9f5c0-24a9-60d5-1a56-2c14fc8547b6`, duración `00:00:00.0000001`.

### PU-447. Validar la fase y el ganador declarado

- **Clase:** `DominoAllFives.Server.Tests.MatchHistoryControllerTests`.
- **Caso ejecutable:** `HasValidWinner_FinalScores_RequiresOneWinningParticipant(Completed,0,False)`.
- **Origen:** [MatchHistoryControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchHistoryControllerTests.cs#L61).
- **Datos:** `(Completed,0,False)`
- **Precondiciones:** Fase Completed, puntos 205 y 100. Sin ganador.
- **Postcondiciones:** Se determina la validez del resultado.
- **Resultado esperado:** HasValidWinner devuelve False.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `b746d872-91bd-614f-2da8-f10128c4dee0`, duración `00:00:00.0000001`.

### PU-448. Validar la fase y el ganador declarado

- **Clase:** `DominoAllFives.Server.Tests.MatchHistoryControllerTests`.
- **Caso ejecutable:** `HasValidWinner_FinalScores_RequiresOneWinningParticipant(Completed,1,True)`.
- **Origen:** [MatchHistoryControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchHistoryControllerTests.cs#L61).
- **Datos:** `(Completed,1,True)`
- **Precondiciones:** Fase Completed, puntos 205 y 100. Ganador declarado 1.
- **Postcondiciones:** Se determina la validez del resultado.
- **Resultado esperado:** HasValidWinner devuelve True.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `c49d9f7b-a58e-4503-bad1-9f9dcf0de271`, duración `00:00:00.0000001`.

### PU-449. Validar la fase y el ganador declarado

- **Clase:** `DominoAllFives.Server.Tests.MatchHistoryControllerTests`.
- **Caso ejecutable:** `HasValidWinner_FinalScores_RequiresOneWinningParticipant(Completed,2,False)`.
- **Origen:** [MatchHistoryControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchHistoryControllerTests.cs#L61).
- **Datos:** `(Completed,2,False)`
- **Precondiciones:** Fase Completed, puntos 205 y 100. Ganador declarado 2.
- **Postcondiciones:** Se determina la validez del resultado.
- **Resultado esperado:** HasValidWinner devuelve False.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `03cfd577-c6c4-3465-4ad8-81c4c87583e6`, duración `00:00:00.0000001`.

### PU-450. Rechazar varios ganadores

- **Clase:** `DominoAllFives.Server.Tests.MatchHistoryControllerTests`.
- **Caso ejecutable:** `HasValidWinner_MultipleWinners_RejectsResult`.
- **Origen:** [MatchHistoryControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchHistoryControllerTests.cs#L132).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Partida completada con ganadores 1 y 2 y puntajes 205 y 200.
- **Postcondiciones:** El resultado queda invalidado.
- **Resultado esperado:** HasValidWinner devuelve false.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `edadc7bb-d2d6-ee3d-b509-1e40f14050f9`, duración `00:00:00.0000001`.

### PU-451. Validar máximo único y rango de puntuación

- **Clase:** `DominoAllFives.Server.Tests.MatchHistoryControllerTests`.
- **Caso ejecutable:** `HasValidWinner_ScoreBoundaries_RequiresUniqueMaximumInRange(100,-1,False)`.
- **Origen:** [MatchHistoryControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchHistoryControllerTests.cs#L87).
- **Datos:** `(100,-1,False)`
- **Precondiciones:** Partida completada. El ganador declarado 1 tiene 100 puntos y el jugador 2 tiene -1.
- **Postcondiciones:** Se determina si el resultado cumple los límites de almacenamiento.
- **Resultado esperado:** HasValidWinner devuelve False.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `37db9adb-e06e-1998-8302-161ba5809d4e`, duración `00:00:00.0000001`.

### PU-452. Validar máximo único y rango de puntuación

- **Clase:** `DominoAllFives.Server.Tests.MatchHistoryControllerTests`.
- **Caso ejecutable:** `HasValidWinner_ScoreBoundaries_RequiresUniqueMaximumInRange(100,100,False)`.
- **Origen:** [MatchHistoryControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchHistoryControllerTests.cs#L87).
- **Datos:** `(100,100,False)`
- **Precondiciones:** Partida completada. El ganador declarado 1 tiene 100 puntos y el jugador 2 tiene 100.
- **Postcondiciones:** Se determina si el resultado cumple los límites de almacenamiento.
- **Resultado esperado:** HasValidWinner devuelve False.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `4bdcb88d-ef98-acd2-61d5-7207e9a2b5f8`, duración `00:00:00.0000001`.

### PU-453. Validar máximo único y rango de puntuación

- **Clase:** `DominoAllFives.Server.Tests.MatchHistoryControllerTests`.
- **Caso ejecutable:** `HasValidWinner_ScoreBoundaries_RequiresUniqueMaximumInRange(32767,0,True)`.
- **Origen:** [MatchHistoryControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchHistoryControllerTests.cs#L87).
- **Datos:** `(32767,0,True)`
- **Precondiciones:** Partida completada. El ganador declarado 1 tiene 32767 puntos y el jugador 2 tiene 0.
- **Postcondiciones:** Se determina si el resultado cumple los límites de almacenamiento.
- **Resultado esperado:** HasValidWinner devuelve True.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `691bf090-b058-ebb3-7711-836720722c44`, duración `00:00:00.0000001`.

### PU-454. Validar máximo único y rango de puntuación

- **Clase:** `DominoAllFives.Server.Tests.MatchHistoryControllerTests`.
- **Caso ejecutable:** `HasValidWinner_ScoreBoundaries_RequiresUniqueMaximumInRange(32768,0,False)`.
- **Origen:** [MatchHistoryControllerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchHistoryControllerTests.cs#L87).
- **Datos:** `(32768,0,False)`
- **Precondiciones:** Partida completada. El ganador declarado 1 tiene 32768 puntos y el jugador 2 tiene 0.
- **Postcondiciones:** Se determina si el resultado cumple los límites de almacenamiento.
- **Resultado esperado:** HasValidWinner devuelve False.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `552f3f91-b60d-4d6b-c151-5767279285e8`, duración `00:00:00.0000001`.

### PU-455. Mostrar el ganador confirmado

- **Clase:** `DominoAllFives.Client.Tests.MatchHistoryTests`.
- **Caso ejecutable:** `DisplayHistory_UsesConfirmedWinnerAndOnlyAccountScores(False,"Pineapple")`.
- **Origen:** [MatchHistoryTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/MatchHistoryTests.cs#L65).
- **Datos:** `(False,"Pineapple")`
- **Precondiciones:** GuestWon=False y cuentas Orange y Pineapple.
- **Postcondiciones:** Se muestran dos cuentas y Pineapple conserva 105 puntos.
- **Resultado esperado:** El nombre del ganador es "Pineapple".
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `1e403a83-551b-7920-ad5e-e4d85aa689a6`, duración `00:00:00.0010000`.

### PU-456. Mostrar el ganador confirmado

- **Clase:** `DominoAllFives.Client.Tests.MatchHistoryTests`.
- **Caso ejecutable:** `DisplayHistory_UsesConfirmedWinnerAndOnlyAccountScores(True,"GUEST")`.
- **Origen:** [MatchHistoryTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/MatchHistoryTests.cs#L65).
- **Datos:** `(True,"GUEST")`
- **Precondiciones:** GuestWon=True y cuentas Orange y Pineapple.
- **Postcondiciones:** Se muestran dos cuentas y Pineapple conserva 60 puntos.
- **Resultado esperado:** El nombre del ganador es "GUEST".
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `27bdc82e-0dd5-e71d-4c7e-6db2d3e033ad`, duración `00:00:00.0000001`.

### PU-457. Mostrar la finalización en hora local

- **Clase:** `DominoAllFives.Client.Tests.MatchHistoryTests`.
- **Caso ejecutable:** `DisplayHistory_UsesLocalCompletionDateWithoutSeconds("en-US")`.
- **Origen:** [MatchHistoryTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/MatchHistoryTests.cs#L96).
- **Datos:** `("en-US")`
- **Precondiciones:** Fecha local 29/12/2026 a las 17:04:51 convertida a UTC. Cultura "en-US".
- **Postcondiciones:** Se formatea la fecha en dos líneas.
- **Resultado esperado:** Fecha corta local seguida de 17:04 sin segundos.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `c0a5cd8e-a160-4fc1-e492-3ec4c2daef6d`, duración `00:00:00.0000001`.

### PU-458. Mostrar la finalización en hora local

- **Clase:** `DominoAllFives.Client.Tests.MatchHistoryTests`.
- **Caso ejecutable:** `DisplayHistory_UsesLocalCompletionDateWithoutSeconds("es-MX")`.
- **Origen:** [MatchHistoryTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/MatchHistoryTests.cs#L96).
- **Datos:** `("es-MX")`
- **Precondiciones:** Fecha local 29/12/2026 a las 17:04:51 convertida a UTC. Cultura "es-MX".
- **Postcondiciones:** Se formatea la fecha en dos líneas.
- **Resultado esperado:** Fecha corta local seguida de 17:04 sin segundos.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `bdac30b5-b9dd-98b0-39a0-2c2a28d8b945`, duración `00:00:00.0000001`.

### PU-459. Mostrar la finalización en hora local

- **Clase:** `DominoAllFives.Client.Tests.MatchHistoryTests`.
- **Caso ejecutable:** `DisplayHistory_UsesLocalCompletionDateWithoutSeconds("pt-BR")`.
- **Origen:** [MatchHistoryTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/MatchHistoryTests.cs#L96).
- **Datos:** `("pt-BR")`
- **Precondiciones:** Fecha local 29/12/2026 a las 17:04:51 convertida a UTC. Cultura "pt-BR".
- **Postcondiciones:** Se formatea la fecha en dos líneas.
- **Resultado esperado:** Fecha corta local seguida de 17:04 sin segundos.
- **Referencia funcional:** HU-CU-23.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `59a27bf7-5791-1da7-eb8b-76a3a70ae02e`, duración `00:00:00.0000001`.

### PU-460. Proyectar la toma del pozo

- **Clase:** `DominoAllFives.Server.Tests.MatchRoundTests`.
- **Caso ejecutable:** `Draw_StockAction_ProjectsActorAndVersion`.
- **Origen:** [MatchRoundTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchRoundTests.cs#L334).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Partida de dos jugadores, semilla 109 y mano sin jugada.
- **Postcondiciones:** El jugador conserva el turno.
- **Resultado esperado:** El aviso identifica al jugador, IsPass es false y la versión aumenta en uno.
- **Referencia funcional:** CU-21 y Anexo A.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `9d9bc7cd-b82a-69e9-e165-6d7b41c0c6cd`, duración `00:00:00.0010000`.

### PU-461. Representar un ranking vacío

- **Clase:** `DominoAllFives.Client.Tests.RankingTests`.
- **Caso ejecutable:** `Ranking_EmptyLeaderboard_PreservesPositionWithoutVictories`.
- **Origen:** [RankingTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/RankingTests.cs#L32).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Lista vacía y posición cero.
- **Postcondiciones:** Se construye el ranking.
- **Resultado esperado:** Cero entradas y posición cero.
- **Referencia funcional:** HU-CU-24.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `bdb60bd4-5bc6-87c8-7c5a-a3a0bf881bab`, duración `00:00:00.0020000`.

### PU-462. Distinguir una lista ausente de una vacía

- **Clase:** `DominoAllFives.Client.Tests.RankingTests`.
- **Caso ejecutable:** `Ranking_MissingLeaderboard_RejectsNullInsteadOfReportingNoPlayers`.
- **Origen:** [RankingTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/RankingTests.cs#L45).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Lista null y posición cero.
- **Postcondiciones:** Se rechaza la construcción.
- **Resultado esperado:** ArgumentNullException para topPlayers.
- **Referencia funcional:** HU-CU-24.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `24809d2b-dc30-ceda-e4df-66e63a2c8ef3`, duración `00:00:00.0010000`.

### PU-463. Combinar el ranking con la posición personal

- **Clase:** `DominoAllFives.Client.Tests.RankingTests`.
- **Caso ejecutable:** `Ranking_RemoteEntriesAndPosition_CombinesBothValues`.
- **Origen:** [RankingTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/RankingTests.cs#L13).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** leader tiene 20 victorias y la posición personal es 7.
- **Postcondiciones:** Se construye el ranking.
- **Resultado esperado:** Se retiene la misma lista y la posición 7.
- **Referencia funcional:** HU-CU-24.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `704cee09-c2c9-9f25-5ae2-d9368d82b2ef`, duración `00:00:00.0000001`.

### PU-464. Exigir verificación al registrar

- **Clase:** `DominoAllFives.Server.Tests.RegistrationRuleTests`.
- **Caso ejecutable:** `Register_MissingVerification_RejectsBeforePersistence`.
- **Origen:** [RegistrationRuleTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/RegistrationRuleTests.cs#L169).
- **Datos:** Sin parámetros. Datos definidos en la preparación.
- **Precondiciones:** Solicitud de registro sin verificación.
- **Postcondiciones:** Se rechaza la solicitud.
- **Resultado esperado:** VerificationRequired.
- **Referencia funcional:** CU-05 y CU-27.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `0b452691-5e99-9a80-bbda-8d3df02ff33a`, duración `00:00:00.0020000`.

### PU-465. Rechazar anfitrión invitado

- **Clase:** `DominoAllFives.Server.Tests.LobbyManagerTests`.
- **Caso ejecutable:** `CreateLobby_Guest_CannotBecomeHost`.
- **Origen:** [LobbyManagerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyManagerTests.cs#L281).
- **Datos:** GUEST_1, capacidad 2, meta 100.
- **Precondiciones:** Sesión representada por un invitado con identificador -1.
- **Postcondiciones:** Se rechaza la creación.
- **Resultado esperado:** UnauthorizedAccessException.
- **Referencia funcional:** CU-17 a CU-21.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `a537f29f-5692-2af5-5056-342dad579541`, duración `00:00:00.0010000`.

### PU-466. Excluir invitados de la recepción del chat

- **Clase:** `DominoAllFives.Server.Tests.LobbyManagerTests`.
- **Caso ejecutable:** `GetChatRecipientIds_MixedLobby_ExcludesGuests`.
- **Origen:** [LobbyManagerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyManagerTests.cs#L295).
- **Datos:** Participantes 1 y -1.
- **Precondiciones:** Sala en espera con el anfitrión y un invitado.
- **Postcondiciones:** Se calculan los destinatarios del mensaje de 1.
- **Resultado esperado:** Solo se devuelve 1.
- **Referencia funcional:** CU-22.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `7003c041-0ff4-1af7-5a84-9363c724dc2c`, duración `00:00:00.0000001`.

### PU-467. Impedir el reingreso de un invitado expulsado

- **Clase:** `DominoAllFives.Server.Tests.LobbyManagerTests`.
- **Caso ejecutable:** `JoinPlayer_ExpelledGuest_CannotReturnToSameLobby`.
- **Origen:** [LobbyManagerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyManagerTests.cs#L310).
- **Datos:** Anfitrión 1 e invitado -1.
- **Precondiciones:** El anfitrión expulsó al invitado.
- **Postcondiciones:** Se rechaza el mismo identificador en la sala de origen.
- **Resultado esperado:** LobbyRuleException con PlayerExpelled.
- **Referencia funcional:** CU-19.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `server-end.trx`, caso `2869a209-f7e2-5386-043f-11f265edb0b2`, duración `00:00:00.0010000`.

### PU-468. Iniciar sesión temporal sin privilegios de cuenta

- **Clase:** `DominoAllFives.Client.Tests.PlayerSessionTests`.
- **Caso ejecutable:** `StartGuest_ValidSession_ParticipatesWithoutAccount`.
- **Origen:** [PlayerSessionTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/PlayerSessionTests.cs#L11).
- **Datos:** GUEST_7 con identificador -7 y GUID de prueba.
- **Precondiciones:** Sesión local vacía.
- **Postcondiciones:** Se conserva el GUID y el identificador temporal.
- **Resultado esperado:** Hay sesión de servidor, PlayerId es nulo y no existe sesión de cuenta.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `ebfb3a4d-da69-d6e5-b833-4e8020777a15`, duración `00:00:00.0010000`.

### PU-469. Rechazar un identificador de invitado no negativo

- **Clase:** `DominoAllFives.Client.Tests.PlayerSessionTests`.
- **Caso ejecutable:** `StartGuest_NonNegativeParticipationId_RejectsIdentity(0)`.
- **Origen:** [PlayerSessionTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/PlayerSessionTests.cs#L28).
- **Datos:** ParticipationId = 0.
- **Precondiciones:** GUID y nombre válidos.
- **Postcondiciones:** Se rechaza el inicio de sesión local.
- **Resultado esperado:** ArgumentOutOfRangeException para participationId.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `d843ebc1-31c8-f327-93cb-e7d89c3123d7`, duración `00:00:00.0030000`.

### PU-470. Rechazar un identificador de invitado no negativo

- **Clase:** `DominoAllFives.Client.Tests.PlayerSessionTests`.
- **Caso ejecutable:** `StartGuest_NonNegativeParticipationId_RejectsIdentity(7)`.
- **Origen:** [PlayerSessionTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/PlayerSessionTests.cs#L28).
- **Datos:** ParticipationId = 7.
- **Precondiciones:** GUID y nombre válidos.
- **Postcondiciones:** Se rechaza el inicio de sesión local.
- **Resultado esperado:** ArgumentOutOfRangeException para participationId.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `649e456e-b6ef-9b00-3054-46a7d1c2a606`, duración `00:00:00.0010000`.

### PU-471. Limpiar la identidad temporal del cliente

- **Clase:** `DominoAllFives.Client.Tests.PlayerSessionTests`.
- **Caso ejecutable:** `Clear_GuestSession_RemovesTemporaryIdentity`.
- **Origen:** [PlayerSessionTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/PlayerSessionTests.cs#L43).
- **Datos:** GUEST_7 con identificador -7.
- **Precondiciones:** Sesión temporal iniciada.
- **Postcondiciones:** La sesión queda vacía.
- **Resultado esperado:** GuestId, ParticipationId, nombre y clave quedan en null.
- **Referencia funcional:** CU-01, CU-02 y CU-04.
- **Resultado obtenido:** Aprobada (Passed).
- **Evidencia:** `cliente-final.trx`, caso `36edc72c-6efa-684e-878c-f1cfbe9060c3`, duración `00:00:00.0010000`.

## Ampliación de comunicación del 31 de diciembre de 2026

Esta revisión de `feature/game-stabilization` parte de `528cd44` y los cambios
locales del bloque 06.2. Incluye 13 pruebas unitarias nuevas. La numeración
continúa la revisión anterior. Las pruebas con servidor WCF local se excluyen
de estas fichas. La evidencia corresponde a la ejecución `Full` de este bloque.

### PU-472. Acceso simultáneo al proxy

- **Clase** `DominoAllFives.Client.Tests.LobbyOperationsTests`
- **Caso ejecutable** `Enter_ConcurrentOperations_RunOneAtATime`
- **Origen** [LobbyOperationsTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/LobbyOperationsTests.cs)
- **Precondiciones** — Un hilo ya ocupa el proxy.
- **Resultado esperado y postcondición** — El segundo espera hasta que el primero termina.
- **Resultado obtenido** — Aprobada.
- **Evidencia** — `Client.trx`, caso `7ea565d5-0429-4e27-9b52-763370a0b9e3`, duración `00:00:00.0030000`.

### PU-473. Reentrada en la sala

- **Clase** `DominoAllFives.Client.Tests.LobbyOperationsTests`
- **Caso ejecutable** `Enter_RecursiveOperation_RejectsReentry`
- **Origen** [LobbyOperationsTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/LobbyOperationsTests.cs)
- **Precondiciones** — El hilo actual ya ocupa el proxy.
- **Resultado esperado y postcondición** — La reentrada produce InvalidOperationException.
- **Resultado obtenido** — Aprobada.
- **Evidencia** — `Client.trx`, caso `4fffb307-8281-ed71-6cfa-895658ed6020`, duración `00:00:00.0030000`.

### PU-474. Liberación tras un fallo

- **Clase** `DominoAllFives.Client.Tests.LobbyOperationsTests`
- **Caso ejecutable** `Enter_PreviousOperationFailed_ReleasesProxy`
- **Origen** [LobbyOperationsTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/LobbyOperationsTests.cs)
- **Precondiciones** — La operación supera el tiempo de espera.
- **Resultado esperado y postcondición** — La siguiente operación obtiene acceso al proxy.
- **Resultado obtenido** — Aprobada.
- **Evidencia** — `Client.trx`, caso `f10c34d0-dce2-3484-366b-718c4d56777b`, duración `00:00:00.0020000`.

### PU-475. Referencia de invitaciones

- **Clase** `DominoAllFives.Client.Tests.LobbyOperationsTests`
- **Caso ejecutable** `LobbyProxy_Invitations_ExposesOnlyPlayerBasedDelivery`
- **Origen** [LobbyOperationsTests.cs](../DominoAllFives.Client/DominoAllFives.Client.Tests/LobbyOperationsTests.cs)
- **Precondiciones** — Se inspecciona el proxy del cliente.
- **Resultado esperado y postcondición** — El proxy de lobby ya no admite envíos por dirección.
- **Resultado obtenido** — Aprobada.
- **Evidencia** — `Client.trx`, caso `16502de9-837b-9334-df90-eb78a9041259`, duración `00:00:00.0010000`.

### PU-476. Invitación por identificador

- **Clase** `DominoAllFives.Server.Tests.LobbyManagerTests`
- **Caso ejecutable** `LobbyContract_Invitations_ExposesOnlyPlayerBasedDelivery`
- **Origen** [LobbyManagerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyManagerTests.cs)
- **Precondiciones** — Se inspeccionan ambos contratos.
- **Resultado esperado y postcondición** — Solo el servicio de invitaciones admite el envío con sesión e ID.
- **Resultado obtenido** — Aprobada.
- **Evidencia** — `Server.trx`, caso `4210d007-8101-a9b0-480c-72c526a89a97`, duración `00:00:00.0010000`.

### PU-477. Inicio de sesión de sala

- **Clase** `DominoAllFives.Server.Tests.LobbyManagerTests`
- **Caso ejecutable** `LobbyContract_Operations_OnlyOpenCanStartSession`
- **Origen** [LobbyManagerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyManagerTests.cs)
- **Precondiciones** — Se inspecciona ILobbyService.
- **Resultado esperado y postcondición** — Solo OpenLobbySession puede iniciar la sesión.
- **Resultado obtenido** — Aprobada.
- **Evidencia** — `Server.trx`, caso `a20aabb8-7c3e-d0b4-1807-271c3d12a2cf`, duración `00:00:00.0000001`.

### PU-478. Consultas sociales independientes

- **Clase** `DominoAllFives.Server.Tests.LobbyManagerTests`
- **Caso ejecutable** `SocialContract_IndependentCalls_CanOpenTheirOwnChannels`
- **Origen** [LobbyManagerTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/LobbyManagerTests.cs)
- **Precondiciones** — Se inspecciona ISocialService.
- **Resultado esperado y postcondición** — Todas las operaciones permiten abrir un canal.
- **Resultado obtenido** — Aprobada.
- **Evidencia** — `Server.trx`, caso `68428da5-2497-aefd-bfb7-a8fb4be03eb2`, duración `00:00:00.0010000`.

### PU-479. Renovación vigente

- **Clase** `DominoAllFives.Server.Tests.MatchCallbackRegistryTests`
- **Caso ejecutable** `RefreshConnection_CurrentRegistration_AcceptsHeartbeat`
- **Origen** [MatchCallbackRegistryTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchCallbackRegistryTests.cs)
- **Precondiciones** — La sesión y el registro siguen activos.
- **Resultado esperado y postcondición** — Se acepta la renovación.
- **Resultado obtenido** — Aprobada.
- **Evidencia** — `Server.trx`, caso `85fbe4c6-7996-f6b9-06b1-fa55668c1961`, duración `00:00:00.0030000`.

### PU-480. Renovación tras desconexión

- **Clase** `DominoAllFives.Server.Tests.MatchCallbackRegistryTests`
- **Caso ejecutable** `RefreshConnection_RemovedRegistration_RejectsLateResponse`
- **Origen** [MatchCallbackRegistryTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchCallbackRegistryTests.cs)
- **Precondiciones** — Se retiró el registro.
- **Resultado esperado y postcondición** — Se rechaza la renovación.
- **Resultado obtenido** — Aprobada.
- **Evidencia** — `Server.trx`, caso `f0b4afbe-c059-4a61-d8d0-35269263d546`, duración `00:00:00.0010000`.

### PU-481. Renovación tras cierre de sesión

- **Clase** `DominoAllFives.Server.Tests.MatchCallbackRegistryTests`
- **Caso ejecutable** `RefreshConnection_EndedSession_RejectsLateResponse`
- **Origen** [MatchCallbackRegistryTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchCallbackRegistryTests.cs)
- **Precondiciones** — La sesión terminó.
- **Resultado esperado y postcondición** — Se rechaza la renovación.
- **Resultado obtenido** — Aprobada.
- **Evidencia** — `Server.trx`, caso `71a9da7b-d005-8009-c23a-fa92de632cf7`, duración `00:00:00.0010000`.

### PU-482. Renovación del canal anterior

- **Clase** `DominoAllFives.Server.Tests.MatchCallbackRegistryTests`
- **Caso ejecutable** `RefreshConnection_ReplacedChannel_RejectsOldHeartbeat`
- **Origen** [MatchCallbackRegistryTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchCallbackRegistryTests.cs)
- **Precondiciones** — El canal fue sustituido.
- **Resultado esperado y postcondición** — El canal anterior no puede renovar el contacto.
- **Resultado obtenido** — Aprobada.
- **Evidencia** — `Server.trx`, caso `f0609357-c3b8-a647-1c30-d8e8c93d6836`, duración `00:00:00.0000001`.

### PU-483. Cierre tardío de canal

- **Clase** `DominoAllFives.Server.Tests.MatchCallbackRegistryTests`
- **Caso ejecutable** `Remove_ReplacedChannel_PreservesNewRegistration`
- **Origen** [MatchCallbackRegistryTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchCallbackRegistryTests.cs)
- **Precondiciones** — Se registraron dos canales sucesivos.
- **Resultado esperado y postcondición** — Al retirar el primero permanece solo el segundo.
- **Resultado obtenido** — Aprobada.
- **Evidencia** — `Server.trx`, caso `743f0f89-1201-0b39-47ca-cbc7a3e4bac4`, duración `00:00:00.0020000`.

### PU-484. Limpieza de sesión

- **Clase** `DominoAllFives.Server.Tests.MatchCallbackRegistryTests`
- **Caso ejecutable** `RemoveSession_ActiveRegistration_RemovesCallback`
- **Origen** [MatchCallbackRegistryTests.cs](../DominoAllFives.Server/DominoAllFives.Server.Tests/MatchCallbackRegistryTests.cs)
- **Precondiciones** — El registro pertenece a la sesión que se retira.
- **Resultado esperado y postcondición** — La lista de callbacks queda vacía.
- **Resultado obtenido** — Aprobada.
- **Evidencia** — `Server.trx`, caso `b18e6a59-3c19-39ae-c703-b7664e2b80a9`, duración `00:00:00.0010000`.
