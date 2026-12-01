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
    src/xbox360_runtime.cpp
    src/xex_inspector.cpp)
target_include_directories(rdk_native_core PUBLIC include)
target_compile_features(rdk_native_core PUBLIC cxx_std_11)

if(RDK_BUILD_TESTS)
    enable_testing()
    add_executable(rdk_native_core_tests tests/core_tests.cpp)
    target_link_libraries(rdk_native_core_tests PRIVATE rdk_native_core)
    add_test(NAME rdk_native_core_tests COMMAND rdk_native_core_tests)
    add_executable(rdk_xbox360_runtime_tests tests/xbox360_runtime_tests.cpp)
    target_link_libraries(rdk_xbox360_runtime_tests PRIVATE rdk_native_core)
    add_test(NAME rdk_xbox360_runtime_tests COMMAND rdk_xbox360_runtime_tests)
endif()

# Cross compilation must set a toolchain before CMake's first project() call. The XEX title is a standalone
# project at native/xbox360 and uses xenosworks/xsdk's verified CMake toolchain and xsdk_add_xex().
if(RDK_BUILD_XEX)
    message(FATAL_ERROR "Configure -S native/xbox360 directly with -DCMAKE_TOOLCHAIN_FILE=<xsdk>/cmake/xsdk.cmake. See native/xbox360/BUILD_WITH_XSDK.md.")
endif()
