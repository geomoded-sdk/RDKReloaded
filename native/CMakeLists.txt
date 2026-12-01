cmake_minimum_required(VERSION 3.20)
project(RdkReloadedNative LANGUAGES CXX)

option(RDK_BUILD_TESTS "Build native-core tests" ON)
option(RDK_BUILD_XEX "Enable Xbox 360 XEX integration target" OFF)

add_library(rdk_native_core
    src/discovery.cpp
    src/library_cache.cpp
    src/metadata.cpp
    src/plugin_registry.cpp
    src/runtime.cpp
    src/xex_inspector.cpp)
target_include_directories(rdk_native_core PUBLIC include)
target_compile_features(rdk_native_core PUBLIC cxx_std_11)

if(RDK_BUILD_TESTS)
    enable_testing()
    add_executable(rdk_native_core_tests tests/core_tests.cpp)
    target_link_libraries(rdk_native_core_tests PRIVATE rdk_native_core)
    add_test(NAME rdk_native_core_tests COMMAND rdk_native_core_tests)
endif()

# This project intentionally does not invent an Xbox 360 compiler, SDK path, or launch API.
# A verified, legitimate target toolchain supplies this adapter and owns XEX packaging.
if(RDK_BUILD_XEX)
    if(NOT DEFINED RDK_XBOX360_ADAPTER_DIR OR RDK_XBOX360_ADAPTER_DIR STREQUAL "")
        message(FATAL_ERROR "RDK_BUILD_XEX requires RDK_XBOX360_ADAPTER_DIR from a verified Xbox 360 homebrew toolchain. No XEX target is supplied by this host-only repository.")
    endif()
    if(NOT EXISTS "${RDK_XBOX360_ADAPTER_DIR}/CMakeLists.txt")
        message(FATAL_ERROR "RDK_XBOX360_ADAPTER_DIR does not contain the required toolchain adapter CMakeLists.txt.")
    endif()
    add_subdirectory("${RDK_XBOX360_ADAPTER_DIR}" rdk_xbox360_adapter)
endif()
