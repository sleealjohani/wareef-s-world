# Wareef's World — developer CLI
#
# A thin, documented front door over Unity's batchmode so a local build and CI run the exact same
# entry points. Run `make help` for the list. Heavy logic lives in Tools/scripts/ so this file stays
# readable; each target is a verb a developer actually needs, nothing speculative.
#
# Override the Unity binary with:  make build-ios UNITY=/path/to/Unity

# --- Configuration ---------------------------------------------------------
PROJECT_ROOT := $(abspath $(dir $(lastword $(MAKEFILE_LIST)))/..)
UNITY_VERSION := $(shell cat "$(PROJECT_ROOT)/ProjectSettings/ProjectVersion.txt" 2>/dev/null | head -1 | cut -d' ' -f2)
LOG := -logFile -

# Best-effort auto-detect of the Unity editor binary for this version, override with UNITY=...
UNITY ?= $(shell \
  if [ -n "$$UNITY_PATH" ]; then echo "$$UNITY_PATH"; \
  elif [ -d "/Applications/Unity/Hub/Editor/$(UNITY_VERSION)" ]; then echo "/Applications/Unity/Hub/Editor/$(UNITY_VERSION)/Unity.app/Contents/MacOS/Unity"; \
  elif [ -d "$$HOME/Unity/Hub/Editor/$(UNITY_VERSION)" ]; then echo "$$HOME/Unity/Hub/Editor/$(UNITY_VERSION)/Editor/Unity"; \
  else echo "unity-not-found"; fi)

UNITY_BATCH := "$(UNITY)" -batchmode -nographics -quit -projectPath "$(PROJECT_ROOT)" $(LOG)

.DEFAULT_GOAL := help
.PHONY: help setup build-ios validate test lint version clean doctor

help: ## Show this help
	@echo "Wareef's World — make targets (Unity $(UNITY_VERSION)):"
	@grep -E '^[a-zA-Z_-]+:.*?## .*$$' $(MAKEFILE_LIST) | \
	  awk 'BEGIN {FS = ":.*?## "}; {printf "  \033[36m%-12s\033[0m %s\n", $$1, $$2}'

setup: ## Verify Unity version, Git LFS, and resolve packages
	@bash "$(PROJECT_ROOT)/Tools/scripts/setup.sh" "$(UNITY)" "$(UNITY_VERSION)"

build-ios: ## Local headless iOS build (same entry point as CI) -> build-output/iOS
	@$(call require_unity)
	$(UNITY_BATCH) -buildTarget iOS -executeMethod WareefsWorld.Editor.CIBuild.PerformIOSBuild

validate: ## Run the scene validator; non-zero exit on any issue
	@$(call require_unity)
	$(UNITY_BATCH) -executeMethod WareefsWorld.Editor.SceneValidator.ValidateForCI

test: ## Run EditMode + PlayMode tests; non-zero exit on failure
	@$(call require_unity)
	@bash "$(PROJECT_ROOT)/Tools/scripts/run-tests.sh" "$(UNITY)" "$(PROJECT_ROOT)"

lint: ## dotnet format / analyzer pass over the C#
	@bash "$(PROJECT_ROOT)/Tools/scripts/lint.sh" "$(PROJECT_ROOT)"

version: ## Bump version across ProjectSettings and tag. Usage: make version v=0.2.0
	@bash "$(PROJECT_ROOT)/Tools/scripts/version.sh" "$(PROJECT_ROOT)" "$(v)"

clean: ## Clear Library, Temp, and build output
	@echo "Cleaning Library/ Temp/ Obj/ build-output/ ..."
	@rm -rf "$(PROJECT_ROOT)/Library" "$(PROJECT_ROOT)/Temp" "$(PROJECT_ROOT)/obj" "$(PROJECT_ROOT)/build-output"
	@echo "Clean."

doctor: ## Diagnose common breakage (settings, scenes, plist keys, plugin flags)
	@bash "$(PROJECT_ROOT)/Tools/scripts/doctor.sh" "$(PROJECT_ROOT)" "$(UNITY)" "$(UNITY_VERSION)"

# --- helpers ---------------------------------------------------------------
define require_unity
	if [ "$(UNITY)" = "unity-not-found" ] || [ ! -x "$(UNITY)" ]; then \
	  echo "ERROR: Unity $(UNITY_VERSION) not found. Set UNITY=/path/to/Unity or install via Unity Hub."; \
	  exit 1; \
	fi
endef
