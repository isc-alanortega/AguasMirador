using EngramaCoreStandar;
using EngramaCoreStandar.Results;

using AguasMirador.API.EngramaLevels.Domain.Interfaces;
using AguasMirador.API.EngramaLevels.Infrastructure.Entity;
using AguasMirador.API.EngramaLevels.Infrastructure.Interfaces;
using AguasMirador.API.Services.Handy;
using AguasMirador.Share.DtoModels.HandySync;
using AguasMirador.Share.Objects.HandySync;

namespace AguasMirador.API.EngramaLevels.Domain.Core
{
	/// <summary>
	/// Dominio Engrama de la configuración Handy: mapeo explícito DTO ↔ Request y
	/// enmascarado del token. No hace HTTP ni sincroniza datos.
	/// </summary>
	public class HandySyncDomain : IHandySyncDomain
	{
		/// <summary>Clave CfgParametro del token Bearer.</summary>
		public const string KeyBearerToken = "HANDY_BEARER_TOKEN";

		/// <summary>Clave CfgParametro de sync automática (1/0).</summary>
		public const string KeyAutoSync = "HANDY_AUTO_SYNC";

		/// <summary>Clave CfgParametro de días de backfill.</summary>
		public const string KeyBackfillDays = "HANDY_BACKFILL_DAYS";

		private readonly IHandySyncRepository repository;
		private readonly IResponseHelper responseHelper;

		/// <summary>
		/// Inicializa repositorio y helper de validación de respuesta Engrama.
		/// </summary>
		public HandySyncDomain(IHandySyncRepository repository, IResponseHelper responseHelper)
		{
			this.repository = repository;
			this.responseHelper = responseHelper;
		}

		/// <inheritdoc />
		public async Task<Response<HandySyncEstado>> GetEstado(DtoGetHandySyncEstado postModel)
		{
			try
			{
				var iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa);

				var estado = await repository.spGetHandySyncEstado(new spGetHandySyncEstado.Request
				{
					iIdEmpresa = iIdEmpresa
				});
				var validation = responseHelper.Validacion<spGetHandySyncEstado.Result, HandySyncEstado>(estado);
				if (!validation.IsSuccess)
				{
					return validation;
				}

				// El SP no expone el token; se lee aparte y solo se devuelve enmascarado.
				// bResult = false = la clave aún no existe → sin token.
				var token = await repository.spGetCfgParametro(new spGetCfgParametro.Request
				{
					iIdEmpresa = iIdEmpresa,
					vchClave = KeyBearerToken
				});
				validation.Data.vchApiKeyMasked = token.bResult ? MaskApiKey(token.vchValor) : string.Empty;

				return validation;
			}
			catch (Exception ex)
			{
				return Response<HandySyncEstado>.BadResult(ex.Message, new());
			}
		}

		/// <inheritdoc />
		public async Task<Response<HandyApiKeyInfo>> SaveApiKey(DtoSaveHandyApiKey postModel)
		{
			try
			{
				// Guardar solo el token crudo (sin "Bearer ") para no duplicar el esquema Authorization.
				var apiKey = HandyApiClient.NormalizeBearerToken(postModel.vchApiKey);
				if (apiKey.Length == 0)
				{
					return Response<HandyApiKeyInfo>.BadResult("La API key de Handy es requerida.", new());
				}

				var iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa);
				var backfillDias = postModel.iBackfillDias <= 0 ? 90 : postModel.iBackfillDias;

				// Se guardan las tres claves; se aborta en la primera que falle.
				var tokenResult = await SaveParametro(iIdEmpresa, KeyBearerToken, apiKey);
				if (!tokenResult.bResult)
				{
					return Response<HandyApiKeyInfo>.BadResult(tokenResult.vchMessage, new());
				}

				var autoResult = await SaveParametro(iIdEmpresa, KeyAutoSync, postModel.bAutoSync ? "1" : "0");
				if (!autoResult.bResult)
				{
					return Response<HandyApiKeyInfo>.BadResult(autoResult.vchMessage, new());
				}

				var backfillResult = await SaveParametro(iIdEmpresa, KeyBackfillDays, backfillDias.ToString());
				if (!backfillResult.bResult)
				{
					return Response<HandyApiKeyInfo>.BadResult(
						string.IsNullOrWhiteSpace(backfillResult.vchMessage)
							? "No se pudo guardar HANDY_BACKFILL_DAYS."
							: backfillResult.vchMessage,
						new());
				}

				// No mapear spSaveCfgParametro.Result → HandyApiKeyInfo (propiedades distintas; AutoMapper falla o deja Data vacío).
				return new Response<HandyApiKeyInfo>
				{
					IsSuccess = true,
					Message = "API Key de Handy guardada correctamente.",
					Data = new HandyApiKeyInfo
					{
						bGuardado = true,
						vchApiKeyMasked = MaskApiKey(apiKey),
						bAutoSync = postModel.bAutoSync
					}
				};
			}
			catch (Exception ex)
			{
				return Response<HandyApiKeyInfo>.BadResult(ex.Message, new());
			}
		}

		/// <summary>Upsert de un parámetro (descripción vacía = conservar la existente).</summary>
		private Task<spSaveCfgParametro.Result> SaveParametro(int iIdEmpresa, string clave, string valor)
		{
			return repository.spSaveCfgParametro(new spSaveCfgParametro.Request
			{
				iIdEmpresa = iIdEmpresa,
				vchClave = clave,
				vchValor = valor,
				vchDescripcion = string.Empty
			});
		}

		/// <summary>Primeros 4 + **** + últimos 4 si length &gt; 8; si es corto solo ****; vacío si no hay token.</summary>
		private static string MaskApiKey(string? value)
		{
			var token = (value ?? string.Empty).Trim();
			if (token.Length == 0)
			{
				return string.Empty;
			}

			return token.Length > 8
				? string.Concat(token.AsSpan(0, 4), "****", token.AsSpan(token.Length - 4))
				: "****";
		}

		/// <summary>Empresa seed = 1 cuando el cliente no envía iIdEmpresa.</summary>
		private static int EmpresaOrDefault(int iIdEmpresa) => iIdEmpresa <= 0 ? 1 : iIdEmpresa;
	}
}
